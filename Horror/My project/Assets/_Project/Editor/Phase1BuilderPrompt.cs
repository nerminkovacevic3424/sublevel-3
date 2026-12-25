using System.IO;
using UnityEditor;

namespace HorrorGame.EditorTools
{
    /// <summary>
    /// After scripts load, offers to build the Phase 1 test scene if it doesn't exist yet.
    /// Asks once per Unity session; choosing "Don't ask again" stops it for this project.
    /// </summary>
    [InitializeOnLoad]
    public static class Phase1BuilderPrompt
    {
        private const string SessionKey = "HorrorGame.Phase1PromptShown";
        private const string NeverKey = "HorrorGame.Phase1PromptNever";

        static Phase1BuilderPrompt()
        {
            EditorApplication.delayCall += MaybePrompt;
        }

        private static void MaybePrompt()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SessionState.GetBool(SessionKey, false)) return;
            if (EditorPrefs.GetBool(NeverKey + PlayerSettings.productGUID, false)) return;
            if (File.Exists(Phase1SceneBuilder.ScenePathPublic)) return;

            SessionState.SetBool(SessionKey, true);

            int choice = EditorUtility.DisplayDialogComplex(
                "Horror – Phase 1",
                "The Phase 1 test scene hasn't been built yet.\n\nBuild it now? This creates the settings, " +
                "player, test corridor and lighting automatically.",
                "Build now", "Later", "Don't ask again");

            if (choice == 0) Phase1SceneBuilder.Build();
            else if (choice == 2) EditorPrefs.SetBool(NeverKey + PlayerSettings.productGUID, true);
        }
    }
}
