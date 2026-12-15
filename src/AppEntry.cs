using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;

namespace StreamLauncher
{
    /// <summary>起動リストの1アプリ分。</summary>
    [DataContract]
    public class AppEntry
    {
        [DataMember] public bool Enabled;
        [DataMember] public string Name;
        /// <summary>exe のパス、またはフォルダ(ExeName を中から探す)。</summary>
        [DataMember(Name = "Path")] public string AppPath;
        [DataMember] public string ExeName;
        [DataMember] public string Args;
        [DataMember] public int WaitAfterSec;
        /// <summary>起動後に上から順に押すボタン名。</summary>
        [DataMember] public string[] ClickButtons;
        [DataMember] public int ClickTimeoutSec;
        /// <summary>ボタン操作で立ち上がるプロセス(起動確認・全部終了で一緒に閉じる)。</summary>
        [DataMember] public string RelatedProcess;
        [DataMember] public bool UseMouseClick;
        [DataMember] public bool CloseOnExit;
        [DataMember] public bool ConfirmBeforeKill;
        /// <summary>「位置を記録」で登録した位置。ClickButtons の [位置N] から参照する。</summary>
        [DataMember] public List<ClickPoint> Points;

        public AppEntry() { SetDefaults(); }

        [OnDeserializing]
        private void OnDeserializing(StreamingContext _) { SetDefaults(); }

        private void SetDefaults()
        {
            Enabled = true;
            Name = "新しいアプリ";
            AppPath = "";
            ExeName = "";
            Args = "";
            WaitAfterSec = 0;
            ClickButtons = new string[0];
            ClickTimeoutSec = 60;
            RelatedProcess = "";
            UseMouseClick = false;
            CloseOnExit = true;
            ConfirmBeforeKill = false;
            Points = new List<ClickPoint>();
        }

        public string ResolveExe() =>
            AppLocator.ResolveExe(AppPath, string.IsNullOrWhiteSpace(ExeName) ? new string[0] : new[] { ExeName.Trim() });

        /// <summary>プロセス名(exe が見つからなくても ExeName から推定)。</summary>
        public string ProcessName
        {
            get
            {
                var exe = ResolveExe() ?? ExeName;
                return string.IsNullOrWhiteSpace(exe) ? null : System.IO.Path.GetFileNameWithoutExtension(exe.Trim());
            }
        }

        public override string ToString() => string.IsNullOrWhiteSpace(Name) ? "(名前なし)" : Name;
    }

    /// <summary>よく使うアプリの初期設定。</summary>
    internal static class Presets
    {
        private static string PF(string sub) =>
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), sub);
        private static string PF86(string sub) =>
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), sub);

        public static AppEntry Obs(bool detect = true)
        {
            var a = new AppEntry
            {
                Name = "OBS",
                ExeName = "obs64.exe",
                WaitAfterSec = 5,
                ConfirmBeforeKill = true, // 強制終了すると録画破損・セーフモード確認が出る
            };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(new[] { PF("obs-studio"), PF86("obs-studio") },
                    "OBS Studio", "OBS Studio", new[] { a.ExeName });
            return a;
        }

        public static AppEntry CastCraft(bool detect = true)
        {
            var a = new AppEntry
            {
                Name = "CastCraft",
                ExeName = "CastCraft.exe",
                Args = "--force-renderer-accessibility", // ボタンを UI Automation で読めるようにする
                ClickButtons = new[] { "Screen", "起動する" },
                RelatedProcess = "CastCraftScreen",
            };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(
                    new[]
                    {
                        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\CastCraft"),
                        PF("CastCraft"),
                    },
                    "CastCraft", "CastCraft", new[] { a.ExeName });
            return a;
        }

        public static AppEntry VSeeFace(bool detect = true)
        {
            var a = new AppEntry { Name = "VSeeFace", ExeName = "VSeeFace.exe" };
            // インストーラーが無く zip 展開のことが多いので、ユーザーフォルダ内も探す
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(new string[0], "VSeeFace", "VSeeFace",
                    new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>VTube Studio(Steam 版)。Steam のライブラリ(別ドライブ含む)から探す。</summary>
        public static AppEntry VTubeStudio(bool detect = true)
        {
            var a = new AppEntry { Name = "VTube Studio", ExeName = "VTube Studio.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(AppLocator.SteamGameFolders("VTube Studio"),
                    null, "VTube Studio", new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>nizima LIVE(Live2D のトラッキング)。インストール先は人によって違うのでアプリ一覧・ショートカットからも探す。</summary>
        public static AppEntry NizimaLive(bool detect = true)
        {
            var a = new AppEntry { Name = "nizima LIVE", ExeName = "nizima_live.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(
                    new List<string>(AppLocator.SteamGameFolders("nizima LIVE")) { PF("nizima LIVE"), PF86("nizima LIVE"), @"C:\nizima LIVE" }.ToArray(),
                    "nizima LIVE", "nizima LIVE", new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>VMagicMirror(VRM のキーボード・マウス連動)。zip 展開なのでユーザーフォルダ内も探す(Steam 版も見る)。</summary>
        public static AppEntry VMagicMirror(bool detect = true)
        {
            var a = new AppEntry { Name = "VMagicMirror", ExeName = "VMagicMirror.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(AppLocator.SteamGameFolders("VMagicMirror"),
                    "VMagicMirror", "VMagicMirror", new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>Warudo(3D VTuber、Steam 版)。Steam のライブラリ(別ドライブ含む)から探す。</summary>
        public static AppEntry Warudo(bool detect = true)
        {
            var a = new AppEntry { Name = "Warudo", ExeName = "Warudo.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(AppLocator.SteamGameFolders("Warudo"),
                    null, "Warudo", new[] { a.ExeName });
            return a;
        }

        /// <summary>マルチコメントビューア(MCV)。zip 展開なのでユーザーフォルダ内も探す。</summary>
        public static AppEntry MultiCommentViewer(bool detect = true)
        {
            var a = new AppEntry { Name = "マルチコメントビューア", ExeName = "MultiCommentViewer.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(new string[0], null, "MultiCommentViewer",
                    new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>ゆかりねっと(音声認識の字幕)。MSI は Program Files\OKAYULU STYLE\ゆかりねっと に入れる(アプリ一覧に場所が載らない)。
        /// 古い zip 版もあるのでユーザーフォルダ内も探し、exe 名が違っても見つけられるよう複数の名前で探す。</summary>
        public static AppEntry Yukarinette(bool detect = true)
        {
            var names = new[] { "Yukarinette.exe", "ゆかりねっと.exe" };
            var a = new AppEntry { Name = "ゆかりねっと", ExeName = names[0] };
            if (!detect) return a;
            a.AppPath = AppLocator.FindAppFolder(
                new[] { PF(@"OKAYULU STYLE\ゆかりねっと"), PF86(@"OKAYULU STYLE\ゆかりねっと") },
                null, "ゆかりねっと", names, AppLocator.UserFolders);
            var exe = AppLocator.ResolveExe(a.AppPath, names);
            if (exe != null) a.ExeName = System.IO.Path.GetFileName(exe);
            return a;
        }

        /// <summary>棒読みちゃん(コメント読み上げ)。zip 展開なのでユーザーフォルダ内も探す。</summary>
        public static AppEntry BouyomiChan(bool detect = true)
        {
            var a = new AppEntry { Name = "棒読みちゃん", ExeName = "BouyomiChan.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(new string[0], null, "棒読みちゃん",
                    new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>VOICEVOX(読み上げ音声)。既定は %LOCALAPPDATA%\Programs\VOICEVOX、変えていてもアプリ一覧から探す。</summary>
        public static AppEntry Voicevox(bool detect = true)
        {
            var a = new AppEntry { Name = "VOICEVOX", ExeName = "VOICEVOX.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(
                    new[] { System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\VOICEVOX") },
                    "VOICEVOX", "VOICEVOX", new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>わんコメ(コメントビューア)。OBS のブラウザソースが読みに来るので OBS より先に起動する。</summary>
        public static AppEntry OneComme(bool detect = true)
        {
            // exe 名が版によって違っても見つけられるように、いくつかの名前で探す
            var names = new[] { "OneComme.exe", "わんコメ.exe" };
            var a = new AppEntry { Name = "わんコメ", ExeName = names[0] };
            if (!detect) return a;
            var programs = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs");
            foreach (var reg in new[] { "わんコメ", "OneComme" })
            {
                a.AppPath = AppLocator.FindAppFolder(
                    new[] { System.IO.Path.Combine(programs, "onecomme"), System.IO.Path.Combine(programs, "わんコメ"), PF("OneComme"), PF("わんコメ") },
                    reg, reg, names, AppLocator.UserFolders);
                if (a.AppPath != "") break;
            }
            var exe = AppLocator.ResolveExe(a.AppPath, names);
            if (exe != null) a.ExeName = System.IO.Path.GetFileName(exe);
            return a;
        }

        /// <summary>VRCast(VRChat アバターを OBS に出す)。zip 展開なのでユーザーフォルダ内も探す。</summary>
        public static AppEntry VRCast(bool detect = true)
        {
            var a = new AppEntry { Name = "VRCast", ExeName = "VRCast.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(new string[0], "VRCast", "VRCast",
                    new[] { a.ExeName }, AppLocator.UserFolders);
            return a;
        }

        /// <summary>CommentDeck(コメント表示)。OBS のブラウザソースが読みに来るので OBS より先に起動する。</summary>
        public static AppEntry CommentDeck(bool detect = true)
        {
            var a = new AppEntry { Name = "CommentDeck", ExeName = "comment-deck.exe" };
            if (detect)
                a.AppPath = AppLocator.FindAppFolder(
                    new[] { System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CommentDeck") },
                    "CommentDeck", "CommentDeck", new[] { a.ExeName });
            return a;
        }

        /// <summary>LiveAnnouncer(配信開始の告知)。zip 展開なので「Windows 起動時に開始」の登録とユーザーフォルダから探す。</summary>
        public static AppEntry LiveAnnouncer(bool detect = true)
        {
            var a = new AppEntry
            {
                Name = "LiveAnnouncer",
                ExeName = "LiveAnnouncer.exe",
                Args = "--startup", // 通知を出さずに通知領域で待機
            };
            if (detect)
            {
                var fromRun = AppLocator.FindRunEntryFolder("LiveAnnouncer");
                a.AppPath = AppLocator.FindAppFolder(fromRun == null ? new string[0] : new[] { fromRun },
                    null, "LiveAnnouncer", new[] { a.ExeName }, AppLocator.UserFolders);
            }
            return a;
        }

        /// <summary>Kuroko(配信の見守り・身バレ防止。配信モニターの引っ越し先)。zip 展開なので「Windows 起動時に開始」の登録とユーザーフォルダから探す。</summary>
        public static AppEntry Kuroko(bool detect = true)
        {
            var a = new AppEntry
            {
                Name = "Kuroko",
                ExeName = "Kuroko.exe",
                Args = "--startup", // 通知を出さずにタスクトレイで待機
            };
            if (detect)
            {
                var fromRun = AppLocator.FindRunEntryFolder("Kuroko");
                a.AppPath = AppLocator.FindAppFolder(fromRun == null ? new string[0] : new[] { fromRun },
                    null, "Kuroko", new[] { a.ExeName }, AppLocator.UserFolders);
            }
            return a;
        }

        /// <summary>初回のリスト。見つからなかったアプリはチェックを外しておく。</summary>
        public static List<AppEntry> Defaults()
        {
            var list = new List<AppEntry> { VSeeFace(), Obs(), CastCraft() };
            foreach (var a in list) a.Enabled = a.ResolveExe() != null;
            return list;
        }
    }
}
