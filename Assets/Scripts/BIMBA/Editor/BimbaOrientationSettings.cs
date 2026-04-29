using UnityEditor;
using UnityEngine;

namespace BIMBA.Editor
{
    /// <summary>
    /// Forces landscape-only orientation and sets the BIMBA_XR splash logo.
    /// Runs automatically when the Editor loads or scripts recompile.
    /// </summary>
    [InitializeOnLoad]
    public static class BimbaOrientationSettings
    {
        private const string LogoPath = "Assets/Textures/BIMBA/BimbaXR_Logo.png";

        static BimbaOrientationSettings()
        {
            ApplyLandscapeOrientation();
            ApplySplashLogo();
        }

        [MenuItem("BIMBA/Apply Landscape Orientation")]
        public static void ApplyLandscapeOrientation()
        {
            PlayerSettings.defaultInterfaceOrientation           = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait           = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft      = true;
            PlayerSettings.allowedAutorotateToLandscapeRight     = true;
            PlayerSettings.Android.resizeableActivity            = false;

            AssetDatabase.SaveAssets();
            Debug.Log("[BIMBA] Orientation locked to Landscape.");
        }

        [MenuItem("BIMBA/Apply Splash Logo")]
        public static void ApplySplashLogo()
        {
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            if (logoSprite == null)
            {
                // PNG imported as Texture2D — load as Texture2D and find the sprite sub-asset
                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(LogoPath);
                foreach (Object asset in assets)
                {
                    if (asset is Sprite s) { logoSprite = s; break; }
                }
            }

            if (logoSprite == null)
            {
                Debug.LogWarning($"[BIMBA] Could not find sprite at {LogoPath}. " +
                                 "Set Texture Type to 'Sprite (2D and UI)' in Import Settings first.");
                return;
            }

            // Replace all existing splash logos with just the BIMBA_XR logo (no Unity logo)
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.logos = new[]
            {
                PlayerSettings.SplashScreenLogo.Create(2.5f, logoSprite),
            };
            PlayerSettings.SplashScreen.backgroundColor = new Color(0.06f, 0.08f, 0.12f, 1f);

            AssetDatabase.SaveAssets();
            Debug.Log("[BIMBA] Splash screen logo set to BimbaXR_Logo.");
        }
    }
}
