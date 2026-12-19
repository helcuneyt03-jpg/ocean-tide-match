using UnityEditor;

namespace GoogleMobileAds.Editor
{
    [InitializeOnLoad]
    internal static class AdMobAppIdConfigurator
    {
        static AdMobAppIdConfigurator()
        {
            Apply();
        }

        public static void Apply()
        {
            var s = GoogleMobileAdsSettings.LoadInstance();
            var so = new SerializedObject(s);
            so.FindProperty("adMobAndroidAppId").stringValue = "ca-app-pub-2475856900887449~8695708540";
            so.FindProperty("adMobIOSAppId").stringValue = "ca-app-pub-2475856900887449~3350389231";
            var ut = so.FindProperty("userTrackingUsageDescription");
            if (ut != null && string.IsNullOrEmpty(ut.stringValue))
                ut.stringValue = "This identifier will be used to deliver personalized ads to you.";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(s);
            AssetDatabase.SaveAssets();
        }
    }
}
