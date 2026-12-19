namespace Coco {
    using System;
    using System.Globalization;

    public static partial class L {
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern ushort GetUserDefaultUILanguage();
        public static readonly bool English=UseEnglish(Environment.GetEnvironmentVariable("COCO_LANG"),DisplayLanguage());
        static CultureInfo DisplayLanguage(){
            // A child PowerShell can inherit an English console UI on a
            // Chinese desktop. Ask Windows for the user's display language.
            try{return CultureInfo.GetCultureInfo(GetUserDefaultUILanguage());}
            catch(CultureNotFoundException){return CultureInfo.CurrentUICulture;}
        }
        public static bool UseEnglish(string preference,CultureInfo system){
            string language=(preference??"").Trim().ToLowerInvariant().Split('-','_')[0];
            if(language=="zh" || language=="en")return language=="en";
            return system.TwoLetterISOLanguageName!="zh";
        }
        public static string Pick(string zh,string en){return English?en:zh;}
        public static string MoodCode(string mood){
            switch((mood??"").Trim().ToLowerInvariant()){
                case "calm":return "平静";
                case "happy":return "开心";
                case "focused":return "专注";
                case "annoyed":return "不爽";
                case "angry":return "生气";
                case "tired":return "疲惫";
                default:return mood;
            }
        }
        public static string KindCode(string kind){
            switch((kind??"").Trim().ToLowerInvariant()){
                case "development":return "开发";
                case "testing":case "verification":return "验证";
                case "research":return "调研";
                default:return kind;
            }
        }
    }
}
