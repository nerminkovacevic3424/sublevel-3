using UnityEngine;
using UnityEditor;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public static class ColdWorks
{
    const int N = 512;
    const string Folder = "Assets/_Project/Textures/ColdWorks/";
    static float Hash(int x,int y)
    {
        unchecked {
            uint k=(uint)(x*1973+y*9277+89173);
            k=(k^(k>>16))*0x7feb352du;
            k=(k^(k>>15))*0x846ca68bu;
            return ((k^(k>>16))&65535)/65535f;
        }
    }
    // Periodic noise keeps runoff and mineral deposits continuous across modular surfaces.
    static float Noise(float u,float v,int w,int h)
    {
        float x=u*w, y=v*h;
        int i=(int)x,j=(int)y,a=(i+1)%w,b=(j+1)%h;
        float s=SmoothStep(0,1,x-i),t=SmoothStep(0,1,y-j);
        return Lerp(Lerp(Hash(i,j),Hash(a,j),s),Lerp(Hash(i,b),Hash(a,b),s),t);
    }
    static Texture2D Save(string name,Color32[] pixels,bool normal)
    {
        string path=Folder+name+".png";
        var tex=new Texture2D(N,N,TextureFormat.RGBA32,false,true);
        tex.SetPixels32(pixels); tex.Apply();
        File.WriteAllBytes(path,tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var ti=(TextureImporter)AssetImporter.GetAtPath(path);
        ti.sRGBTexture=false;
        ti.textureType=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        ti.wrapMode=TextureWrapMode.Repeat;
        ti.anisoLevel=4; ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static (Texture2D,Texture2D) Surface(string type)
    {
        var color=new Color32[N*N]; var height=new float[N*N];
        for(int y=0;y<N;y++) for(int x=0;x<N;x++)
        {
            float u=x/(float)N,v=y/(float)N;
            float grain=Hash(x,y)-.5f;
            float cloud=Noise(u,v,5,5)*.52f+Noise(u,v,13,13)*.26f+Noise(u,v,38,38)*.14f+Noise(u,v,95,95)*.08f;
            float salt=Noise(u,v,80,80), streak=Noise(u,v,118,4);
            float bleach=SmoothStep(0,1,Clamp01((cloud+grain*.14f-.55f)*5));
            float grey=.47f+.24f*(cloud-.45f)+grain*.11f;
            float h=cloud+grain*.1f;
            Color c=new Color(grey*.92f,grey*1.09f,grey*1.06f);
            switch(type)
            {
                case "Oxide":
                    float rust=SmoothStep(0,1,(cloud+.22f*streak+.17f*salt+grain*.1f-.76f)*9);
                    c=Color.Lerp(c*(.78f+.42f*streak),new Color(.69f,.27f,.11f)*(salt+.44f),rust);
                    h+=rust*.22f+grain*.08f;
                    break;
                case "Cast":
                    float pores=salt>.81f?.22f:0;
                    c*=.76f+.44f*streak-pores;
                    c=Color.Lerp(c,new Color(.73f,.77f,.69f),bleach*.55f);
                    h+=.3f*salt-pores;
                    break;
                case "Enamel":
                    float chip=Clamp01((salt+grain*.18f+cloud*.4f-1.02f)*12);
                    float stripe=(v>.23f && v<.34f || v>.36f && v<.372f)?1f:0;
                    c=Color.Lerp(c,new Color(.92f,.53f,.13f),stripe*(1-chip)*.85f);
                    c=Color.Lerp(c,new Color(.25f,.18f,.12f),chip);
                    h+=stripe*.08f-chip*.28f;
                    break;
                case "Marrow":
                    float veins=Exp(-Abs(cloud+.07f*salt-.48f)*72);
                    c=Color.Lerp(c,new Color(.66f,.18f,.22f),veins*.83f+bleach*.15f);
                    h+=veins*.14f;
                    break;
                case "Peat":
                    c=Color.Lerp(c,new Color(.57f,.48f,.23f),bleach);
                    c*=.69f+.56f*salt; h+=salt*.4f;
                    break;
                case "Canvas":
                    float rib=Sin((x+y)*PI/3)*Cos((x-y)*PI/4);
                    c*=1+rib*.22f; h+=rib*.15f;
                    break;
                case "Bluing":
                    float cut=Noise(u,v,6,210);
                    c*=.81f+.4f*cut; h+=cut*.13f;
                    if(cut>.88f && cloud>.48f) c=new Color(.85f,.79f,.61f);
                    break;
            }
            c.a=1; color[y*N+x]=c; height[y*N+x]=h;
        }
        var normals=new Color32[N*N];
        for(int y=0;y<N;y++) for(int x=0;x<N;x++)
        {
            float dx=height[y*N+(x+N-1)%N]-height[y*N+(x+1)%N];
            float dy=height[((y+N-1)%N)*N+x]-height[((y+1)%N)*N+x];
            Vector3 n=new Vector3(dx,dy,1).normalized;
            normals[y*N+x]=new Color(.5f+.5f*n.x,.5f+.5f*n.y,.5f+.5f*n.z);
        }
        return (Save(type,color,false),Save(type+"Relief",normals,true));
    }

    public static void Prepare()
    {
        Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
        var maps=new Dictionary<string,(Texture2D,Texture2D)>();
        foreach(string key in new[]{"Cast","Oxide","Enamel","Marrow","Peat","Canvas","Bluing"}) maps[key]=Surface(key);
        int count=0;
        foreach(var id in AssetDatabase.FindAssets("t:Material",new[]{"Assets/_Project"}))
        {
            string path=AssetDatabase.GUIDToAssetPath(id);
            if(!path.EndsWith(".mat")) continue;
            Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m.shader.name!="Universal Render Pipeline/Lit" || m.GetFloat("_Surface")>0) continue;
            string n=m.name.ToLowerInvariant();
            bool Has(string pattern)=>Regex.IsMatch(n,pattern);
            string kind=Has("doorplates|liftcab|corrugated|paintedmetal|doormetal")?"Enamel":
                Has("infected|crawler|stalker|brute|overseer|howler|warden|soldier|deadskin|corpse|skin|growth|wound")?"Marrow":
                Has("forest|gravel|mud|pine|wood|rock|fern|shrub|tree|stump|trunk|cliff|branch")?"Peat":
                Has("concrete|cement|ceramic|tiles|ceiling|wall|floor")?"Cast":
                Has("sleeve|arm|body_|curtain|sheet|cotton|glove|tent|leather|bag|overalls")?"Canvas":
                Has("^vm_|^pk_|gun|rifle|pistol|axe|revolver|shotgun|smg|brass|steel|puzzle|card|battery|med|ammo")?"Bluing":"Oxide";
            var pair=maps[kind];
            float size=kind=="Enamel"?1:kind=="Canvas"?4:kind=="Bluing"?3:kind=="Marrow"?2:Has("^f_")?2:1;
            m.SetTexture("_DetailAlbedoMap",pair.Item1);
            m.SetTexture("_DetailNormalMap",pair.Item2);
            m.SetTextureScale("_DetailAlbedoMap",Vector2.one*size);
            m.SetFloat("_DetailNormalMapScale",kind=="Cast"?.85f:.54f);
            m.SetFloat("_DetailAlbedoMapScale",1);
            m.DisableKeyword("_DETAIL_SCALED"); m.EnableKeyword("_DETAIL_MULX2");
            if(Has("concretefloor|walkway|diamondplate|m_tiles|morguesteel")) m.SetFloat("_Smoothness",.82f);
            if(Has("m_concretewall|m_ceiling|menuconcrete")) m.SetColor("_BaseColor",new Color(.62f,.84f,.82f));
            if(Has("m_doorplates|liftcab|m_paintedmetal")) m.SetColor("_BaseColor",new Color(.85f,.93f,.89f));
            EditorUtility.SetDirty(m); count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[ColdWorks] Detailed "+count+" materials");
        if(count<250) throw new System.Exception("Incomplete material pass");
        HorrorGame.EditorTools.ReleaseBuilder.BuildCheck();
    }
}
