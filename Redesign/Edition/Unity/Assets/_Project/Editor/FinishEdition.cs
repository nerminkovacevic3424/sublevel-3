using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using HorrorGame.EditorTools;

public static class FinishEdition
{
    const string Base = "Assets/_Project/Textures/ColdWorks/";
    public static void Apply()
    {
        int count=0;
        foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/_Project"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);
            if(!path.EndsWith(".mat")) continue;
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            string surface = m.name switch
            {
                "M_ConcreteWall" or "M_Ceiling" or "MenuConcrete" or "Concrete" => "Spall",
                "M_ConcreteFloor" => "Tread",
                "M_PaintedMetal" or "M_RustMetal" or "M_RustPipe" or "M_DoorPlates" or "DoorMetal" or "MenuMetal" or "LiftCab" or "RustyPipe" or "SteelPlate" => "Sheet",
                _ => null
            };
            if(surface==null || !m.HasProperty("_BaseMap")) continue;
            string image=Base+surface+".png";
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(image);
            if(!tex) throw new InvalidDataException(image);
            m.SetTexture("_BaseMap",tex);
            if(m.HasProperty("_MainTex")) m.SetTexture("_MainTex",tex);
            if(m.name=="M_RustMetal" || m.name=="M_RustPipe")
                m.SetColor("_BaseColor",new Color(.93f,.68f,.51f));
            if(m.name=="M_ConcreteWall") m.SetColor("_BaseColor",new Color(.8f,.91f,.89f));
            if(m.name=="M_ConcreteFloor") m.SetColor("_BaseColor",new Color(.84f,.87f,.84f));
            EditorUtility.SetDirty(m); count++;
        }
        Debug.Log("[Edition] Base maps changed on "+count+" materials");
        if(count<8) throw new Exception("Missing materials");
        AssetDatabase.SaveAssets();
    }
    public static void CheckAndBuild()
    {
        Apply();
        ReleaseBuilder.BuildCheck();
        ReleaseBuilder.Build();
    }
}
