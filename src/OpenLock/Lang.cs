using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace OpenLock
{
    internal static class Lang
    {
        internal sealed class Option
        {
            internal readonly string Code;
            internal readonly string NativeName;
            internal Option(string code, string nativeName) { Code = code; NativeName = nativeName; }
            public override string ToString() { return NativeName; }
        }

        internal static readonly Option[] Options =
        {
            new Option("tr", "Türkçe"),
            new Option("en", "English"),
            new Option("zh", "中文"),
            new Option("hi", "हिन्दी"),
            new Option("es", "Español"),
            new Option("fr", "Français"),
            new Option("ar", "العربية"),
            new Option("bn", "বাংলা"),
            new Option("pt", "Português"),
            new Option("ru", "Русский"),
            new Option("ja", "日本語"),
            new Option("pa", "ਪੰਜਾਬੀ"),
            new Option("de", "Deutsch"),
            new Option("id", "Bahasa Indonesia"),
            new Option("te", "తెలుగు")
        };

        private static readonly Dictionary<string, string[]> table = Build();
        private static string code = "en";
        private static string file;

        internal static event Action Changed;

        internal static string Code { get { return code; } }

        internal static void Init(string path)
        {
            file = path;
            if (File.Exists(file))
            {
                string saved = File.ReadAllText(file, Encoding.UTF8).Trim();
                if (IndexOf(saved) >= 0) code = saved;
            }
        }

        internal static void Set(string newCode)
        {
            if (IndexOf(newCode) < 0) return;
            code = newCode;
            try
            {
                if (!string.IsNullOrEmpty(file))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file));
                    File.WriteAllText(file, code, Encoding.UTF8);
                }
            }
            catch { }
            if (Changed != null) Changed();
        }

        internal static string T(string key)
        {
            string[] row;
            if (!table.TryGetValue(key, out row)) return key;
            int i = IndexOf(code);
            return i >= 0 && i < row.Length ? row[i] : row[0];
        }

        internal static string F(string key, params object[] args) { return string.Format(CultureInfo.InvariantCulture, T(key), args); }

        internal static void ApplyMain(Window window)
        {
            BrandTypography.ApplyApplication(window);
            if (window == null) return;
            window.Title = T("window_title");
            SetText(window, "AppTitleText", T("window_title"));
            SetText(window, "BadgeText", T("badge_live"));
            SetText(window, "HeadlineText", T("headline"));
            SetText(window, "SubheadText", T("subhead"));
            SetText(window, "Feature1Title", T("feat1_t"));
            SetText(window, "Feature1Desc", T("feat1_d"));
            SetText(window, "Feature2Title", T("feat2_t"));
            SetText(window, "Feature2Desc", T("feat2_d"));
            var awake = window.FindName("AwakeCheck") as CheckBox;
            if (awake != null) awake.Content = T("awake");
            var lockBtn = window.FindName("LockButton") as Button;
            if (lockBtn != null && (lockBtn.Content == null || lockBtn.Content.ToString().IndexOf("·", StringComparison.Ordinal) < 0))
                lockBtn.Content = T("lock");
            SetContent(window, "DemoButton", T("demo"));
            SetContent(window, "WindowsButton", T("windows"));
            var status = window.FindName("StatusText") as TextBlock;
            if (status != null && (status.Text == null || status.Text.StartsWith("Hazır", StringComparison.Ordinal) || status.Text.StartsWith("Ready", StringComparison.Ordinal)))
                status.Text = T("status_ready");
            SetText(window, "WarningText", T("warning"));
            SetText(window, "PinHeaderLabel", T("pin_header"));
            SetText(window, "ActivityHeaderLabel", T("activity_header"));
            SetText(window, "CurrentPinLabel", T("lbl_current"));
            SetText(window, "NewPinLabel", T("lbl_new"));
            SetText(window, "RepeatPinLabel", T("lbl_repeat"));
            SetContent(window, "ChangePinButton", T("btn_change_pin"));
            var pinStatus = window.FindName("PinStatus") as TextBlock;
            if (pinStatus != null && IsDefaultPinStatus(pinStatus.Text)) pinStatus.Text = T("pin_status_default");
            SetText(window, "FooterText", T("footer"));
            var min = window.FindName("MinimizeButton") as Button;
            if (min != null) min.ToolTip = T("tip_min");
            var close = window.FindName("CloseButton") as Button;
            if (close != null) close.ToolTip = T("tip_close");
        }

        internal static void ApplyPrompt(Window prompt)
        {
            AppAssets.ApplyPromptLogo(prompt);
            BrandTypography.ApplyApplication(prompt);
            if (prompt == null) return;
            prompt.Title = T("prompt_window_title");
            SetText(prompt, "PromptSubtitle", T("prompt_sub"));
            SetText(prompt, "HidePromptButton", T("hide_prompt"));
            SetContent(prompt, "WindowsLockButton", T("btn_win_lock_prompt"));
            SetText(prompt, "LockInfo", T("lock_info"));
            var keypad = prompt.FindName("Keypad") as UniformGrid;
            if (keypad != null)
                foreach (Button button in keypad.Children)
                {
                    string tag = button.Tag as string;
                    if (tag == "back") button.Content = T("key_del");
                    else if (tag == "enter") button.Content = T("key_open");
                }
        }

        private static bool IsDefaultPinStatus(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            return text.IndexOf("Windows", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("güncellendi", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("updated", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void SetText(FrameworkElement root, string name, string text)
        {
            var block = root.FindName(name) as TextBlock;
            if (block != null) block.Text = text;
        }

        private static void SetContent(FrameworkElement root, string name, string text)
        {
            var button = root.FindName(name) as Button;
            if (button != null) button.Content = text;
        }

        private static int IndexOf(string langCode)
        {
            for (int i = 0; i < Options.Length; i++)
                if (string.Equals(Options[i].Code, langCode, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private static string[] Row(params string[] values) { return values; }

        private static Dictionary<string, string[]> Build()
        {
            var m = new Dictionary<string, string[]>(StringComparer.Ordinal);
            m["window_title"] = Row("OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock", "OpenLock");
            m["badge_live"] = Row("●  CANLI EKRAN KORUMASI", "●  LIVE SCREEN GUARD", "●  实时屏幕保护", "●  लाइव स्क्रीन सुरक्षा", "●  PROTECCIÓN EN VIVO", "●  PROTECTION ÉCRAN ACTIF", "●  حماية الشاشة الحية", "●  লাইভ স্ক্রিন সুরক্ষা", "●  PROTEÇÃO AO VIVO", "●  ЗАЩИТА ЭКРАНА", "●  ライブ画面保護", "●  ਲਾਈਵ ਸਕਰੀਨ ਸੁਰੱਖਿਆ", "●  LIVE-BILDSCHIRMSCHUTZ", "●  PELINDUNG LAYAR LIVE", "●  లైవ్ స్క్రీన్ రక్షణ");
            m["headline"] = Row("Ekran açık.\nKontrol sende.", "Screen stays on.\nYou stay in control.", "屏幕保持开启。\n控制权在你手中。", "स्क्रीन चालू रहती है।\nनियंत्रण आपके पास।", "Pantalla encendida.\nTú controlas.", "Écran allumé.\nVous gardez le contrôle.", "الشاشة تبقى مفعّلة.\nالتحكم لديك.", "স্ক্রিন চালু থাকে।\nনিয়ন্ত্রণ আপনার।", "Tela ligada.\nVocê no controle.", "Экран включён.\nКонтроль у вас.", "画面はオンのまま。\n操作はあなた次第。", "ਸਕ੍ਰੀਨ ਚਾਲੂ ਰਹਿੰਦੀ ਹੈ।\nਕੰਟਰੋਲ ਤੁਹਾਡੇ ਕੋਲ।", "Bildschirm bleibt an.\nKontrolle bei dir.", "Layar tetap menyala.\nKendali di tanganmu.", "స్క్రీన్ ఆన్‌లో ఉంటుంది.\nనియంత్రణ మీ చేతిలో.");
            m["subhead"] = Row("İşin ekranda aksın; masadan uzaklaşınca\nklavye ve fare PIN ile kilitlensin.", "Work stays visible on screen; when you step away,\nkeyboard and mouse stay PIN-locked.", "屏幕工作继续；离开时\n键盘鼠标需 PIN。", "काम स्क्रीन पर चलता रहे; हटें तो\nकीबोर्ड-माउस PIN से बंद।", "El trabajo sigue en pantalla; al alejarte,\nteclado y ratón quedan bajo PIN.", "Le travail reste à l'écran; en vous éloignant,\nclavier et souris sous PIN.", "العمل يبقى على الشاشة؛ عند الابتعاد\nالإدخال مقفل بالرقم.", "স্ক্রিনে কাজ চলবে; সরে গেলে\nকীবোর্ড-মাউস PIN-এ বন্ধ।", "O trabalho segue na tela; ao se afastar,\nteclado e mouse sob PIN.", "Работа на экране; когда отходите —\nввод под PIN.", "画面の作業は継続；離れると\n入力は PIN で保護。", "ਕੰਮ ਸਕ੍ਰੀਨ ਤੇ; ਦੂਰ ਜਾਣ ਤੇ\nਇਨਪੁੱਟ PIN ਤੇ।", "Arbeit bleibt sichtbar; bei Abwesenheit\nEingaben per PIN gesperrt.", "Pekerjaan tetap di layar; saat pergi,\ninput dikunci PIN.", "పని స్క్రీన్‌పై కొనసాగుతుంది; దూరంగా వెళ్లినప్పుడు\nఇన్‌పుట్ PIN లో లాక్.");
            m["feat1_t"] = Row("Görüntü canlı kalır", "Display stays live", "画面保持实时", "डिस्प्ले लाइव रहता है", "La imagen sigue viva", "L'affichage reste actif", "العرض يبقى حياً", "ডিসপ্লে লাইভ থাকে", "Imagem permanece viva", "Изображение живое", "画面はライブのまま", "ਡਿਸਪਲੇ ਲਾਈਵ ਰਹਿੰਦੀ ਹੈ", "Anzeige bleibt live", "Tampilan tetap live", "డిస్ప్లే లైవ్‌గా ఉంటుంది");
            m["feat1_d"] = Row("Ekran görüntüsü alınmaz.", "No screen snapshot is taken.", "不截取屏幕快照。", "स्क्रीनशॉट alınmaz.", "No se captura pantalla.", "Pas de capture d'écran.", "لا تُلتقط لقطة شاشة.", "স্ক্রিনশট নেওয়া হয় না।", "Sem captura de tela.", "Снимок экрана не делается.", "スクリーンショットは取りません。", "ਸਕ੍ਰੀਨਸ਼ਾਟ ਨਹੀਂ ਲੈਂਦੇ।", "Kein Screenshot.", "Tanpa tangkapan layar.", "స్క్రీన్‌షాట్ తీయరు.");
            m["feat2_t"] = Row("İşlemler devam eder", "Work keeps running", "任务继续运行", "काम चलता रहता है", "Los procesos continúan", "Les tâches continuent", "المهام تستمر", "কাজ চলতে থাকে", "Processos continuam", "Процессы продолжаются", "処理は継続", "ਕੰਮ ਚੱਲਦਾ ਰਹਿੰਦਾ ਹੈ", "Arbeit läuft weiter", "Proses tetap jalan", "పనులు కొనసాగుతాయి");
            m["feat2_d"] = Row("Açık programlar kapatılmaz.", "Open apps are not closed.", "打开的程序不会关闭。", "खुले ऐप बंद नहीं होते।", "Las apps abiertas no se cierran.", "Les apps ouvertes restent.", "التطبيقات المفتوحة لا تُغلق.", "খোলা অ্যাপ বন্ধ হয় না।", "Apps abertos não fecham.", "Открытые приложения не закрываются.", "開いたアプリは終了しません。", "ਖੁੱਲ੍ਹੇ ਐਪ ਬੰਦ ਨਹੀਂ ਹੁੰਦੇ।", "Offene Apps bleiben offen.", "Aplikasi terbuka tidak ditutup.", "తెరిచిన యాప్‌లు మూసరు.");
            m["awake"] = Row("Uygulama açıkken otomatik uykuyu önle", "Prevent sleep while app is open", "应用打开时阻止睡眠", "ऐप खुले होने पर नींद रोकें", "Evitar suspensión con la app abierta", "Empêcher la veille tant que l'app est ouverte", "منع السكون أثناء تشغيل التطبيق", "অ্যাপ খোলা থাকলে ঘুম আটকান", "Evitar suspensão com o app aberto", "Блокировать сон, пока приложение открыто", "アプリ起動中はスリープ防止", "ਐਪ ਖੁੱਲ੍ਹੀ ਹੋਣ ਤੇ ਨੀਂਦ ਰੋਕੋ", "Ruhezustand verhindern, solange App läuft", "Cegah tidur saat app terbuka", "యాప్ తెరిచి ఉన్నప్పుడు నిద్ర నిరోధించు");
            m["lock"] = Row("Ekranı kilitle", "Lock screen", "锁定屏幕", "स्क्रीन लॉक करें", "Bloquear pantalla", "Verrouiller l'écran", "قفل الشاشة", "স্ক্রিন লক করুন", "Bloquear tela", "Заблокировать экран", "画面をロック", "ਸਕ੍ਰੀਨ ਲਾਕ ਕਰੋ", "Bildschirm sperren", "Kunci layar", "స్క్రీన్ లాక్ చేయండి");
            m["demo"] = Row("15 saniye dene", "Try for 15 seconds", "试用 15 秒", "15 सेकंड आज़माएँ", "Probar 15 segundos", "Essai 15 secondes", "تجربة 15 ثانية", "15 সেকেন্ড চেষ্টা", "Testar 15 segundos", "Проба 15 секунд", "15秒お試し", "15 ਸਕਿੰਟ ਅਜ਼ਮਾਓ", "15 Sekunden testen", "Coba 15 detik", "15 సెకన్లు ప్రయత్నించండి");
            m["windows"] = Row("Windows ile güvenli kilitle", "Secure lock with Windows", "使用 Windows 安全锁定", "Windows से सुरक्षित लॉक", "Bloqueo seguro con Windows", "Verrouillage Windows sécurisé", "قفل آمن عبر Windows", "Windows দিয়ে নিরাপদ লক", "Bloqueio seguro com Windows", "Безопасная блокировка Windows", "Windows で安全にロック", "Windows ਨਾਲ ਸੁਰੱਖਿਅਤ ਲਾਕ", "Sichere Windows-Sperre", "Kunci aman dengan Windows", "Windows తో సురక్షిత లాక్");
            m["status_ready"] = Row("Hazır · Ctrl + Alt + L ile kilitle", "Ready · Lock with Ctrl + Alt + L", "就绪 · Ctrl + Alt + L 锁定", "तैयार · Ctrl + Alt + L से लॉक", "Listo · Ctrl + Alt + L", "Prêt · Ctrl + Alt + L", "جاهز · Ctrl + Alt + L", "প্রস্তুত · Ctrl + Alt + L", "Pronto · Ctrl + Alt + L", "Готово · Ctrl + Alt + L", "準備完了 · Ctrl + Alt + L", "ਤਿਆਰ · Ctrl + Alt + L", "Bereit · Ctrl + Alt + L", "Siap · Ctrl + Alt + L", "సిద్ధం · Ctrl + Alt + L");
            m["warning"] = Row("Şeffaf kilit tam Windows kilidi değildir. Hassas ortamda Win + L kullan.", "Transparent lock is not full Windows lock. Use Win + L for strict security.", "透明锁定不等于 Windows 完全锁定。高敏感请用 Win + L。", "पारदर्शी लॉक पूर्ण Windows लॉक नहीं। संवेदनशील जगह पर Win + L।", "No es el bloqueo completo de Windows. En datos sensibles: Win + L.", "Ce n'est pas le verrou Windows complet. Données sensibles : Win + L.", "ليس قفل Windows الكامل. للبيئات الحساسة: Win + L.", "পূর্ণ Windows লক নয়। সংবেদনশীল ক্ষেত্রে Win + L।", "Não é o bloqueio completo do Windows. Use Win + L se for sensível.", "Это не полная блокировка Windows. Для строгой защиты — Win + L.", "完全な Windows ロックではありません。機密環境は Win + L。", "ਪੂਰਾ Windows ਲਾਕ ਨਹੀਂ। ਸੰਵੇਦਨਸ਼ੀਲ ਥਾਂ ਤੇ Win + L।", "Kein vollständiger Windows-Lock. Bei sensiblen Daten: Win + L.", "Bukan kunci Windows penuh. Data sensitif: Win + L.", "పూర్తి Windows లాక్ కాదు. సున్నితమైన వాతావరణంలో Win + L.");
            m["pin_header"] = Row("PIN ayarları", "PIN settings", "PIN 设置", "PIN सेटिंग", "Ajustes de PIN", "Réglages PIN", "إعدادات الرقم السري", "PIN সেটিংস", "Configurações de PIN", "Настройки PIN", "PIN 設定", "PIN ਸੈਟਿੰਗ", "PIN-Einstellungen", "Pengaturan PIN", "PIN సెట్టింగ్‌లు");
            m["pin_setup_banner"] = Row("Kullanmaya başlamak için bir PIN oluştur.", "Create a PIN to use OpenLock.", "使用前请创建 PIN。", "उपयोग के लिए PIN बनाएँ।", "Crea un PIN para usar OpenLock.", "Créez un PIN pour utiliser OpenLock.", "أنشئ رقماً لاستخدام OpenLock.", "OpenLock ব্যবহারের জন্য PIN তৈরি করুন।", "Crie um PIN para usar o OpenLock.", "Создайте PIN для OpenLock.", "OpenLock を使うには PIN を作成してください。", "OpenLock ਵਰਤਣ ਲਈ PIN ਬਣਾਓ।", "Erstellen Sie eine PIN für OpenLock.", "Buat PIN untuk menggunakan OpenLock.", "OpenLock వాడడానికి PIN సృష్టించండి.");
            m["pin_setup_hint"] = Row("4–12 rakam seç.", "Choose 4–12 digits below.", "在下方选择 4–12 位数字。", "नीचे 4–12 अंक चुनें।", "Elige 4–12 dígitos abajo.", "Choisissez 4–12 chiffres ci-dessous.", "اختر 4–12 رقماً أدناه.", "নিচে ৪–১২ সংখ্যা বেছে নিন।", "Escolha 4–12 dígitos abaixo.", "Выберите 4–12 цифр ниже.", "下で 4–12 桁を選んでください。", "ਹੇਠਾਂ 4–12 ਅੰਕ ਚੁਣੋ।", "Wählen Sie unten 4–12 Ziffern.", "Pilih 4–12 digit di bawah.", "కింద 4–12 అంకెలు ఎంచుకోండి.");
            m["lbl_current"] = Row("Mevcut PIN", "Current PIN", "当前 PIN", "वर्तमान PIN", "PIN actual", "PIN actuel", "الرقم الحالي", "বর্তমান PIN", "PIN atual", "Текущий PIN", "現在の PIN", "ਮੌਜੂਦਾ PIN", "Aktuelle PIN", "PIN saat ini", "ప్రస్తుత PIN");
            m["lbl_new"] = Row("Yeni PIN (4–12 rakam)", "New PIN (4–12 digits)", "新 PIN（4–12 位数字）", "नया PIN (4–12 अंक)", "Nuevo PIN (4–12 dígitos)", "Nouveau PIN (4–12 chiffres)", "رقم جديد (4–12)", "নতুন PIN (৪–১২ সংখ্যা)", "Novo PIN (4–12 dígitos)", "Новый PIN (4–12 цифр)", "新しい PIN（4–12桁）", "ਨਵਾਂ PIN (4–12 ਅੰਕ)", "Neue PIN (4–12 Ziffern)", "PIN baru (4–12 digit)", "కొత్త PIN (4–12 అంకెలు)");
            m["lbl_repeat"] = Row("Yeni PIN tekrar", "Repeat new PIN", "重复新 PIN", "नया PIN दोबारा", "Repetir PIN", "Répéter le PIN", "تأكيد الرقم", "PIN আবার", "Repetir PIN", "Повтор PIN", "PIN を再入力", "ਨਵਾਂ PIN ਦੁਬਾਰਾ", "PIN wiederholen", "Ulangi PIN", "PIN మళ్ళీ");
            m["btn_change_pin"] = Row("PIN'i güncelle", "Update PIN", "更新 PIN", "PIN अपडेट करें", "Actualizar PIN", "Mettre à jour le PIN", "تحديث الرقم", "PIN আপডেট", "Atualizar PIN", "Обновить PIN", "PIN を更新", "PIN ਅਪਡੇਟ", "PIN aktualisieren", "Perbarui PIN", "PIN నవీకరించు");
            m["btn_set_pin"] = Row("PIN belirle", "Set PIN", "设置 PIN", "PIN सेट करें", "Definir PIN", "Définir le PIN", "تعيين الرقم", "PIN সেট করুন", "Definir PIN", "Задать PIN", "PIN を設定", "PIN ਸੈੱਟ ਕਰੋ", "PIN festlegen", "Atur PIN", "PIN సెట్ చేయండి");
            m["pin_status_default"] = Row("PIN yalnızca bu bilgisayarda şifreli saklanır. Windows parolan okunmaz.", "Your PIN is stored encrypted on this device only. Your Windows password is never read.", "PIN 仅在本机加密存储。不读取 Windows 密码。", "PIN केवल इस डिवाइस पर एन्क्रिप्टेड। Windows पासवर्ड नहीं पढ़ा जाता।", "El PIN se guarda cifrado solo en este equipo. No leemos tu contraseña de Windows.", "Le PIN est chiffré sur cet appareil uniquement. Mot de passe Windows non lu.", "يُخزَّن الرقم مشفّراً على هذا الجهاز فقط. لا نقرأ كلمة Windows.", "PIN শুধু এই পিসিতে এনক্রিপ্টেড। Windows পাসওয়ার্ড পড়া হয় না।", "O PIN fica cifrado só neste PC. Senha do Windows não é lida.", "PIN хранится в зашифрованном виде только на этом ПК. Пароль Windows не читается.", "PIN はこの端末にのみ暗号化保存。Windows パスワードは読み取りません。", "PIN ਸਿਰਫ਼ ਇਸ ਡਿਵਾਈਸ ਤੇ ਐਨਕ੍ਰਿਪਟਿਡ। Windows ਪਾਸਵਰਡ ਨਹੀਂ ਪੜ੍ਹਦੇ।", "PIN nur verschlüsselt auf diesem Gerät. Windows-Passwort wird nicht gelesen.", "PIN disimpan terenkripsi di perangkat ini saja. Kata sandi Windows tidak dibaca.", "PIN ఈ PC లోనే ఎన్‌క్రిప్ట్‌గా ఉంటుంది. Windows పాస్‌వర్డ్ చదవరు.");
            m["pin_status_setup"] = Row("Hatırlayacağın bir PIN seç. Yalnızca bu bilgisayarda şifreli saklanır.", "Choose a PIN you will remember. It is stored encrypted on this device only.", "请选择便于记忆的 PIN，仅在本机加密存储。", "याद रखने योग्य PIN चुनें। केवल इस डिवाइस पर एन्क्रिप्टेड।", "Elige un PIN que recuerdes. Se guarda cifrado solo en este equipo.", "Choisissez un PIN mémorable. Stocké chiffré sur cet appareil uniquement.", "اختر رقماً تتذكره. يُخزَّن مشفّراً على هذا الجهاز فقط.", "মনে রাখার মতো PIN বেছে নিন। শুধু এই পিসিতে এনক্রিপ্টেড।", "Escolha um PIN fácil de lembrar. Armazenado cifrado só neste PC.", "Выберите запоминающийся PIN. Хранится в зашифрованном виде только на этом ПК.", "覚えやすい PIN を選んでください。この端末にのみ暗号化保存。", "ਯਾਦ ਰੱਖਣ ਯੋਗ PIN ਚੁਣੋ। ਸਿਰਫ਼ ਇਸ ਡਿਵਾਈਸ ਤੇ ਐਨਕ੍ਰਿਪਟਿਡ।", "Wählen Sie eine merkbare PIN. Nur verschlüsselt auf diesem Gerät.", "Pilih PIN yang mudah diingat. Disimpan terenkripsi di perangkat ini.", "గుర్తుంచుకునే PIN ఎంచుకోండి. ఈ PC లోనే ఎన్‌క్రిప్ట్‌గా ఉంటుంది.");
            m["footer"] = Row("YEREL • İNTERNETSİZ • REKLAMSIZ", "LOCAL • OFFLINE • NO ADS", "本地 • 离线 • 无广告", "स्थानीय • ऑफ़लाइन • बिना विज्ञापन", "LOCAL • SIN INTERNET • SIN ANUNCIOS", "LOCAL • HORS LIGNE • SANS PUB", "محلي • دون إنترنت • بلا إعلانات", "স্থানীয় • অফলাইন • বিজ্ঞাপন নেই", "LOCAL • OFFLINE • SEM ANÚNCIOS", "ЛОКАЛЬНО • БЕЗ СЕТИ • БЕЗ РЕКЛАМЫ", "ローカル • オフライン • 広告なし", "ਸਥਾਨਕ • ਔਫਲਾਈਨ • ਕੋਈ ਇਸ਼ਤਿਹਾਰ ਨਹੀਂ", "LOKAL • OFFLINE • KEINE WERBUNG", "LOKAL • OFFLINE • TANPA IKLAN", "స్థానికం • ఆఫ్‌లైన్ • ప్రజా ప్రకటనలు లేవు");
            m["tip_min"] = Row("Görev çubuğuna küçült", "Minimize to taskbar", "最小化到任务栏", "सूचना क्षेत्र में छोटा करें", "Minimizar a la bandeja", "Réduire dans la zone de notification", "تصغير إلى منطقة الإشعارات", "নোটিফিকেশনে ছোট করুন", "Minimizar para a bandeja", "Свернуть в трей", "通知領域へ最小化", "ਨੋਟੀਫਿਕੇਸ਼ਨ ਵਿੱਚ ਛੋਟਾ ਕਰੋ", "In Infobereich minimieren", "Minimalkan ke area notifikasi", "నోటిఫికేషన్‌లో కుదించు");
            m["tip_close"] = Row("Uygulamayı kapat", "Close application", "关闭应用", "ऐप बंद करें", "Cerrar aplicación", "Fermer l'application", "إغلاق التطبيق", "অ্যাপ বন্ধ করুন", "Fechar aplicativo", "Закрыть приложение", "アプリを終了", "ਐਪ ਬੰਦ ਕਰੋ", "Anwendung schließen", "Tutup aplikasi", "యాప్ మూసివేయండి");
            m["already_running"] = Row("OpenLock zaten çalışıyor. Bildirim alanındaki kilit simgesinden açabilirsin.", "OpenLock is already running. Open it from the tray lock icon.", "OpenLock 已在运行。从托盘图标打开。", "OpenLock पहले से चल रहा है। ट्रे आइकन से खोलें。", "OpenLock ya está en ejecución. Ábrelo desde la bandeja。", "OpenLock est déjà en cours. Ouvrez-le depuis la barre d'état.", "OpenLock يعمل بالفعل. افتحه من أيقونة الدرج.", "OpenLock ইতিমধ্যে চলছে। ট্রে থেকে খুলুন.", "OpenLock já está em execução. Abra pela bandeja.", "OpenLock уже запущен. Откройте из трея.", "OpenLock は既に実行中です。トレイから開いてください。", "OpenLock ਪਹਿਲਾਂ ਤੋਂ ਚੱਲ ਰਿਹਾ ਹੈ। ਟ੍ਰੇ ਤੋਂ ਖੋਲ੍ਹੋ।", "OpenLock läuft bereits. Über das Tray-Symbol öffnen.", "OpenLock sudah berjalan. Buka dari baki sistem.", "OpenLock ఇప్పటికే నడుస్తోంది. ట్రే నుండి తెరవండి.");
            m["error_unexpected"] = Row("Uygulama beklenmeyen bir hatayla karşılaştı. Kilit etkinse Windows kilidi istendi.\n", "The app hit an unexpected error. If locked, Windows lock was requested.\n", "应用遇到意外错误。若已锁定，已请求 Windows 锁定。\n", "अप्रत्याशित त्रुटि। लॉक पर Windows लॉक अनुरोध।\n", "Error inesperado. Si estaba bloqueado, se pidió bloqueo de Windows.\n", "Erreur inattendue. Si verrouillé, verrouillage Windows demandé.\n", "خطأ غير متوقع. إذا كان مقفلاً، طُلب قفل Windows.\n", "অপ্রত্যাশিত ত্রুটি। লক থাকলে Windows লক অনুরোধ।\n", "Erro inesperado. Se bloqueado, bloqueio Windows solicitado.\n", "Неожиданная ошибка. При блокировке запрошена блокировка Windows.\n", "予期しないエラー。ロック中は Windows ロックを要求しました。\n", "ਅਣਕਿਆਸੀ ਗਲਤੀ। ਲਾਕ ਹੋਣ ਤੇ Windows ਲਾਕ।\n", "Unerwarteter Fehler. Bei Sperre Windows-Sperre angefordert.\n", "Kesalahan tak terduga. Jika terkunci, kunci Windows diminta.\n", "అనుకోని లోపం. లాక్ ఉంటే Windows లాక్ అభ్యర్థించబడింది.\n");
            m["error_start"] = Row("OpenLock başlatılamadı.\n", "OpenLock could not start.\n", "OpenLock 无法启动。\n", "OpenLock शुरू नहीं हुआ।\n", "No se pudo iniciar OpenLock.\n", "OpenLock n'a pas pu démarrer.\n", "تعذر تشغيل OpenLock.\n", "OpenLock শুরু হয়নি।\n", "Não foi possível iniciar o OpenLock.\n", "Не удалось запустить OpenLock.\n", "OpenLock を起動できませんでした。\n", "OpenLock ਚਾਲੂ ਨਹੀਂ ਹੋਇਆ।\n", "OpenLock konnte nicht starten.\n", "OpenLock tidak dapat dimulai.\n", "OpenLock ప్రారంభం కాలేదు.\n");
            m["hotkey_busy"] = Row("Kısayol kullanımda · Paneldeki kilitle düğmesini kullan", "Hotkey in use · Use the Lock button in the panel", "快捷键占用 · 请用面板上的锁定按钮", "हॉटकी व्यस्त · पैनल में लॉक बटन", "Atajo en uso · Usa el botón Bloquear", "Raccourci occupé · Utilisez le bouton Verrouiller", "الاختصار مستخدم · استخدم زر القفل", "শর্টকাট ব্যস্ত · প্যানেলে লক বাটন", "Atalho em uso · Use o botão Bloquear", "Горячая клавиша занята · Кнопка в панели", "ホットキー使用中 · パネルのロック", "ਸ਼ਾਰਟਕੱਟ ਵਿਅਸਤ · ਪੈਨਲ ਬਟਨ", "Tastenkürzel belegt · Sperren-Button", "Pintasan dipakai · Gunakan tombol Kunci", "హాట్‌కీ బిజీ · ప్యానెల్ లాక్ బటన్");
            m["cancel_lock"] = Row("İptal et · {0}", "Cancel · {0}", "取消 · {0}", "रद्द · {0}", "Cancelar · {0}", "Annuler · {0}", "إلغاء · {0}", "বাতিল · {0}", "Cancelar · {0}", "Отмена · {0}", "キャンセル · {0}", "ਰੱਦ · {0}", "Abbrechen · {0}", "Batal · {0}", "రద్దు · {0}");
            m["status_trial_prep"] = Row("Deneme 15 saniye sonra kendiliğinden açılır", "Trial unlocks automatically after 15 seconds", "试用 15 秒后自动解锁", "15 सेकंड बाद स्वतः खुलेगा", "La prueba se abre sola a los 15 s", "L'essai se déverrouille après 15 s", "تُفتح التجربة تلقائياً بعد 15 ثانية", "১৫ সেকেন্ড পর নিজে খুলবে", "Teste abre sozinho em 15 s", "Проба откроется через 15 с", "15秒で自動解除", "15 ਸਕਿੰਟ ਬਾਅਦ ਖੁਲ੍ਹੇਗਾ", "Test öffnet sich nach 15 s", "Uji coba terbuka otomatis 15 dtk", "15 సెకన్ల తర్వాత తెరుచుకుంటుంది");
            m["status_lock_prep"] = Row("Kilit hazırlanıyor · Açık programına geçebilirsin", "Preparing lock · Switch to your open app", "准备锁定 · 可切换到您的应用", "लॉक तैयार · अपने ऐप पर जाएँ", "Preparando bloqueo · Cambia a tu app", "Préparation du verrou · Passez à votre app", "جاري التحضير · انتقل لتطبيقك", "লক প্রস্তুত · অ্যাপে যান", "Preparando bloqueio · Vá para seu app", "Подготовка блокировки · Переключитесь в приложение", "ロック準備中 · アプリに戻れます", "ਲਾਕ ਤਿਆਰ · ਐਪ ਤੇ ਜਾਓ", "Sperre wird vorbereitet · Zur App wechseln", "Menyiapkan kunci · Buka app Anda", "లాక్ సిద్ధం · మీ యాప్‌కు వెళ్లండి");
            m["status_cancelled"] = Row("Kilitleme iptal edildi", "Lock cancelled", "已取消锁定", "लॉक रद्द", "Bloqueo cancelado", "Verrouillage annulé", "تم إلغاء القفل", "লক বাতিল", "Bloqueio cancelado", "Блокировка отменена", "ロックをキャンセル", "ਲਾਕ ਰੱਦ", "Sperre abgebrochen", "Kunci dibatalkan", "లాక్ రద్దు");
            m["status_awake_fail"] = Row("Otomatik uyku engellenemedi · Güç ayarlarını kontrol et", "Could not prevent sleep · Check power settings", "无法阻止睡眠 · 检查电源设置", "नींद रोकी नहीं जा सकी · बिजली सेटिंग", "No se pudo evitar suspensión · Revisa energía", "Veille non bloquée · Vérifiez l'alimentation", "تعذر منع السكون · تحقق من الطاقة", "ঘুম আটকানো যায়নি · পাওয়ার সেটিং", "Não foi possível evitar suspensão · Verifique energia", "Не удалось заблокировать сон · Питание", "スリープ防止できず · 電源設定", "ਨੀਂਦ ਨਹੀਂ ਰੁਕੀ · ਪਾਵਰ ਸੈਟਿੰਗ", "Ruhezustand nicht verhindert · Energie", "Tidak bisa cegah tidur · Cek daya", "నిద్ర నిరోధించలేకపోయింది · పవర్");
            m["pin_wait"] = Row("{0} saniye bekle.", "Wait {0} seconds.", "请等待 {0} 秒。", "{0} सेकंड प्रतीक्षा।", "Espera {0} segundos.", "Attendez {0} secondes.", "انتظر {0} ثانية.", "{0} সেকেন্ড অপেক্ষা.", "Aguarde {0} segundos.", "Подождите {0} с.", "{0} 秒お待ちください。", "{0} ਸਕਿੰਟ ਉਡੀਕੋ।", "{0} Sekunden warten.", "Tunggu {0} detik.", "{0} సెకన్లు వేచి.");
            m["pin_mismatch"] = Row("Yeni PIN'ler aynı olmalı ve 4–12 rakam içermeli.", "New PINs must match and be 4–12 digits.", "新 PIN 须一致且为 4–12 位数字。", "नए PIN मेल खाने चाहिए, 4–12 अंक।", "Los PIN nuevos deben coincidir (4–12 dígitos).", "Les nouveaux PIN doivent correspondre (4–12 chiffres).", "يجب أن يتطابق الرقمان (4–12).", "নতুন PIN মিলতে হবে, ৪–১২ সংখ্যা।", "PINs novos devem coincidir (4–12 dígitos).", "Новые PIN должны совпадать (4–12 цифр).", "新しい PIN は一致し 4–12 桁。", "ਨਵੇਂ PIN ਮੇਲ ਖਾਣੇ ਚਾਹੀਦੇ, 4–12 ਅੰਕ।", "Neue PINs müssen übereinstimmen (4–12).", "PIN baru harus sama (4–12 digit).", "కొత్త PIN లు సరిపోవాలి (4–12 అంకెలు).");
            m["pin_required_before_lock"] = Row("Kilitlemeden önce PIN belirlemelisin.\r\nAşağıdan şifreni oluştur.", "Set your PIN before locking.\r\nCreate one below in PIN settings.", "锁定前请先设置 PIN。\r\n在下方 PIN 设置中创建。", "लॉक से पहले PIN सेट करें।\r\nनीचे PIN बनाएँ।", "Define tu PIN antes de bloquear.\r\nCréalo abajo en ajustes.", "Définissez votre PIN avant de verrouiller.\r\nCréez-le ci-dessous.", "عيّن الرقم قبل القفل.\r\nأنشئه أدناه.", "লকের আগে PIN সেট করুন।\r\nনিচে তৈরি করুন।", "Defina o PIN antes de bloquear.\r\nCrie abaixo.", "Задайте PIN перед блокировкой.\r\nСоздайте ниже.", "ロック前に PIN を設定してください。\r\n下で作成。", "ਲਾਕ ਤੋਂ ਪਹਿਲਾਂ PIN ਸੈੱਟ ਕਰੋ।\r\nਹੇਠਾਂ ਬਣਾਓ।", "Legen Sie die PIN vor dem Sperren fest.\r\nErstellen Sie sie unten.", "Atur PIN sebelum mengunci.\r\nBuat di bawah.", "లాక్ చేయడానికి ముందు PIN సెట్ చేయండి.\r\nకింద సృష్టించండి.");
            m["pin_required_short"] = Row("Önce PIN belirle.", "Set your PIN first.", "请先设置 PIN。", "पहले PIN सेट करें।", "Primero define tu PIN.", "Définissez d'abord votre PIN.", "عيّن الرقم أولاً.", "আগে PIN সেট করুন।", "Defina o PIN primeiro.", "Сначала задайте PIN.", "先に PIN を設定。", "ਪਹਿਲਾਂ PIN ਸੈੱਟ ਕਰੋ।", "Zuerst PIN festlegen.", "Atur PIN dulu.", "ముందు PIN సెట్ చేయండి.");
            m["pin_wrong_current"] = Row("Mevcut PIN yanlış.", "Current PIN is wrong.", "当前 PIN 错误。", "वर्तमान PIN गलत।", "PIN actual incorrecto.", "PIN actuel incorrect.", "الرقم الحالي خاطئ.", "বর্তমান PIN ভুল.", "PIN atual incorreto.", "Неверный текущий PIN.", "現在の PIN が違います。", "ਮੌਜੂਦਾ PIN ਗਲਤ।", "Aktuelle PIN falsch.", "PIN saat ini salah.", "ప్రస్తుత PIN తప్పు.");
            m["pin_saved"] = Row("PIN güncellendi. Windows parolan değişmedi.", "PIN updated. Your Windows password was not changed.", "PIN 已更新。Windows 密码未更改。", "PIN अपडेट। Windows पासवर्ड नहीं बदला।", "PIN actualizado. Tu contraseña de Windows no cambió.", "PIN mis à jour. Mot de passe Windows inchangé.", "تم تحديث الرقم. كلمة Windows لم تتغير.", "PIN আপডেট। Windows পাসওয়ার্ড বদলায়নি.", "PIN atualizado. Senha do Windows inalterada.", "PIN обновлён. Пароль Windows не менялся.", "PIN を更新。Windows パスワードは変更なし。", "PIN ਅਪਡੇਟ। Windows ਪਾਸਵਰਡ ਨਹੀਂ ਬਦਲਿਆ।", "PIN aktualisiert. Windows-Passwort unverändert.", "PIN diperbarui. Kata sandi Windows tidak berubah.", "PIN నవీకరించబడింది. Windows పాస్‌వర్డ్ మారలేదు.");
            m["pin_save_fail"] = Row("PIN kaydedilemedi. Uygulamayı yazılabilir bir klasörde çalıştır.", "Could not save PIN. Run the app from a writable folder.", "无法保存 PIN。请在可写文件夹运行。", "PIN सहेजा नहीं जा सका। लिखने योग्य फ़ोल्डर से चलाएँ。", "No se guardó el PIN. Ejecuta desde carpeta con permiso.", "PIN non enregistré. Lancez depuis un dossier accessible en écriture.", "تعذر حفظ الرقم. شغّل من مجلد قابل للكتابة.", "PIN সংরক্ষণ হয়নি। লেখার ফোল্ডারে চালান.", "Não foi possível salvar o PIN. Execute de pasta gravável.", "Не удалось сохранить PIN. Запустите из доступной для записи папки.", "PIN を保存できません。書き込み可能なフォルダで実行。", "PIN ਸੇਵ ਨਹੀਂ ਹੋਇਆ। ਲਿਖਣ ਯੋਗ ਫੋਲ੍ਹਡਰ ਵਿੱਚ ਚਲਾਓ।", "PIN nicht gespeichert. Aus beschreibbarem Ordner starten.", "PIN tidak tersimpan. Jalankan dari folder yang dapat ditulis.", "PIN సేవ్ కాలేదు. రాయదగిన ఫోల్డర్ నుండి నడపండి.");
            m["tray_open"] = Row("Paneli aç", "Open panel", "打开面板", "पैनल खोलें", "Abrir panel", "Ouvrir le panneau", "فتح اللوحة", "প্যানেল খুলুন", "Abrir painel", "Открыть панель", "パネルを開く", "ਪੈਨਲ ਖੋਲ੍ਹੋ", "Panel öffnen", "Buka panel", "ప్యానెల్ తెరవండి");
            m["tray_lock"] = Row("Ekranı kilitle", "Lock screen", "锁定屏幕", "स्क्रीन लॉक", "Bloquear pantalla", "Verrouiller", "قفل الشاشة", "স্ক্রিন লক", "Bloquear tela", "Заблокировать", "画面ロック", "ਸਕ੍ਰੀਨ ਲਾਕ", "Bildschirm sperren", "Kunci layar", "స్క్రీన్ లాక్");
            m["tray_exit"] = Row("Çıkış", "Exit", "退出", "बाहर", "Salir", "Quitter", "خروج", "প্রস্থান", "Sair", "Выход", "終了", "ਬਾਹਰ", "Beenden", "Keluar", "నిష్క్రమణ");
            m["tray_balloon"] = Row("Bildirim alanında çalışıyor. Ctrl + Alt + L ile kilitle.", "Running in the tray. Lock with Ctrl + Alt + L.", "在托盘中运行。Ctrl + Alt + L 锁定。", "ट्रे में चल रहा है। Ctrl + Alt + L।", "En la bandeja. Ctrl + Alt + L.", "Dans la barre d'état. Ctrl + Alt + L.", "يعمل في الدرج. Ctrl + Alt + L.", "ট্রেতে চলছে। Ctrl + Alt + L.", "Na bandeja. Ctrl + Alt + L.", "В трее. Ctrl + Alt + L.", "トレイで実行中。Ctrl + Alt + L。", "ਟ੍ਰੇ ਵਿੱਚ। Ctrl + Alt + L.", "Im Infobereich. Ctrl + Alt + L.", "Di baki. Ctrl + Alt + L.", "ట్రేలో. Ctrl + Alt + L.");
            m["win_lock_ok"] = Row("Windows'a kilitleme isteği gönderildi", "Windows lock requested", "已请求 Windows 锁定", "Windows लॉक अनुरोध", "Bloqueo de Windows solicitado", "Verrouillage Windows demandé", "طُلب قفل Windows", "Windows লক অনুরোধ", "Bloqueio Windows solicitado", "Запрошена блокировка Windows", "Windows ロックを要求", "Windows ਲਾਕ ਅਨੁਰੋਧ", "Windows-Sperre angefordert", "Kunci Windows diminta", "Windows లాక్ అభ్యర్థించబడింది");
            m["win_lock_fail"] = Row("Windows kilidi başlatılamadı. Win + L kullanabilirsin.", "Windows lock failed. You can use Win + L.", "Windows 锁定失败。可用 Win + L。", "Windows लॉक विफल। Win + L।", "Falló bloqueo Windows. Usa Win + L.", "Échec du verrou Windows. Win + L.", "فشل قفل Windows. استخدم Win + L.", "Windows লক ব্যর্থ। Win + L.", "Falha no bloqueio. Use Win + L.", "Не удалось заблокировать. Win + L.", "Windows ロック失敗。Win + L。", "Windows ਲਾਕ ਅਸਫਲ। Win + L.", "Windows-Sperre fehlgeschlagen. Win + L.", "Kunci Windows gagal. Gunakan Win + L.", "Windows లాక్ విఫలం. Win + L.");
            m["lock_start_fail"] = Row("Kilit başlatılamadı: ", "Could not start lock: ", "无法开始锁定：", "लॉक शुरू नहीं: ", "No se pudo bloquear: ", "Verrouillage impossible : ", "تعذر بدء القفل: ", "লক শুরু হয়নি: ", "Não foi possível bloquear: ", "Не удалось заблокировать: ", "ロック開始失敗: ", "ਲਾਕ ਸ਼ੁਰੂ ਨਹੀਂ: ", "Sperre konnte nicht starten: ", "Tidak bisa mulai kunci: ", "లాక్ ప్రారంభం కాలేదు: ");
            m["guard_start_fail"] = Row("Kilit bekçisi başlatılamadı. Yeniden dene.", "Lock guard could not start. Try again.", "无法启动锁定守护。请重试。", "लॉक गार्ड शुरू नहीं। पुनः प्रयास।", "No se pudo iniciar el guardián. Reintenta.", "Le gardien n'a pas démarré. Réessayez.", "تعذر تشغيل الحارس. أعد المحاولة.", "লক গার্ড শুরু হয়নি। আবার চেষ্টা করুন।", "Guardião não iniciou. Tente de novo.", "Не удалось запустить страж. Повторите.", "ロックガードを起動できません。再試行。", "ਲਾਕ ਗਾਰਡ ਸ਼ੁਰੂ ਨਹੀਂ। ਦੁਬਾਰਾ ਕੋਸ਼ਿਸ਼।", "Wächter konnte nicht starten. Erneut.", "Penjaga kunci gagal. Coba lagi.", "లాక్ గార్డ్ ప్రారంభం కాలేదు. మళ్ళీ.");
            m["win_session_resume"] = Row("Windows oturumu açıldı — OpenLock PIN'ini gir.", "Windows session unlocked — enter your OpenLock PIN.", "Windows 已解锁 — 请输入 OpenLock PIN。", "Windows खुला — OpenLock PIN दर्ज करें।", "Sesión Windows desbloqueada — ingresa el PIN.", "Session Windows déverrouillée — entrez le PIN.", "تم فتح Windows — أدخل رقم OpenLock.", "Windows খোলা — OpenLock PIN দিন।", "Sessão Windows aberta — digite o PIN.", "Сеанс Windows разблокирован — введите PIN.", "Windows が解除されました — PIN を入力。", "Windows ਖੁੱਲ੍ਹਿਆ — OpenLock PIN ਦਿਓ।", "Windows entsperrt — OpenLock-PIN eingeben.", "Sesi Windows terbuka — masukkan PIN.", "Windows అన్‌లాక్ — OpenLock PIN ఇవ్వండి.");
            m["pin_store_fail"] = Row("PIN ayarı kaydedilemedi. Klasör yazılabilir olmalı.", "PIN settings could not be saved. The folder must be writable.", "无法保存 PIN 设置。文件夹必须可写。", "PIN सहेजा नहीं जा सका। फ़ोल्डर लिखने योग्य होना चाहिए।", "No se guardó el PIN. La carpeta debe ser editable.", "PIN non enregistré. Le dossier doit être inscriptible.", "تعذر حفظ الرقم. يجب أن يكون المجلد قابلاً للكتابة.", "PIN সংরক্ষণ হয়নি। ফোল্ডার লেখার অনুমতি দরকার।", "PIN não salvo. A pasta deve permitir escrita.", "PIN не сохранён. Папка должна быть доступна для записи.", "PIN を保存できません。フォルダに書き込み権限が必要です。", "PIN ਸੁਰੱਖਿਅਤ ਨਹੀਂ। ਫੋਲਡਰ ਲਿਖਣਯੋਗ ਹੋਣਾ ਚਾਹੀਦਾ ਹੈ।", "PIN nicht gespeichert. Ordner muss beschreibbar sein.", "PIN tidak tersimpan. Folder harus dapat ditulis.", "PIN సేవ్ కాలేదు. ఫోల్డర్‌కు రాయగలిగే అనుమతి అవసరం.");
            m["demo_badge"] = Row("DENEME  ·  {0} sn sonra açılır", "TRIAL  ·  unlocks in {0}s", "试用 · {0}秒后解锁", "ट्रायल · {0} सेकंड", "PRUEBA · abre en {0}s", "ESSAI · ouvre dans {0}s", "تجربة · تفتح خلال {0} ث", "ট্রায়াল · {0} সে", "TESTE · abre em {0}s", "ПРОБА · через {0} с", "試用 · 残り {0} 秒", "ਟ੍ਰਾਇਲ · {0} ਸਕਿੰਟ", "TEST · in {0}s", "UJI COBA · {0} dtk", "ట్రయల్ · {0} సె");
            m["prompt_title"] = Row("Ekran korumada", "Screen protected", "屏幕受保护", "स्क्रीन सुरक्षित", "Pantalla protegida", "Écran protégé", "الشاشة محمية", "স্ক্রিন সুরক্ষিত", "Tela protegida", "Экран защищён", "画面保護中", "ਸਕ੍ਰੀਨ ਸੁਰੱਖਿਤ", "Bildschirm geschützt", "Layar dilindungi", "స్క్రీన్ రక్షించబడింది");
            m["prompt_demo_title"] = Row("Deneme kilidi", "Trial lock", "试用锁定", "ट्रायल लॉक", "Bloqueo de prueba", "Verrou d'essai", "قفل تجريبي", "ট্রায়াল লক", "Bloqueio de teste", "Пробная блокировка", "試用ロック", "ਟ੍ਰਾਇਲ ਲਾਕ", "Test-Sperre", "Kunci uji coba", "ట్రయల్ లాక్");
            m["prompt_sub"] = Row("Devam etmek için PIN'ini gir.", "Enter your PIN to continue.", "输入 PIN 以继续。", "जारी रखने के लिए PIN दर्ज करें।", "Introduce tu PIN para continuar.", "Entrez votre PIN pour continuer.", "أدخل الرقم للمتابعة.", "চালিয়ে যেতে PIN দিন.", "Digite o PIN para continuar.", "Введите PIN для продолжения.", "続行するには PIN を入力。", "ਜਾਰੀ ਰੱਖਣ ਲਈ PIN ਦਿਓ।", "PIN eingeben, um fortzufahren.", "Masukkan PIN untuk melanjutkan.", "కొనసాగించడానికి PIN ఇవ్వండి.");
            m["prompt_window_title"] = Row("OpenLock — PIN gerekli", "OpenLock — PIN required", "OpenLock — 需要 PIN", "OpenLock — PIN आवश्यक", "OpenLock — PIN requerido", "OpenLock — PIN requis", "OpenLock — الرقم مطلوب", "OpenLock — PIN দরকার", "OpenLock — PIN necessário", "OpenLock — нужен PIN", "OpenLock — PIN が必要", "OpenLock — PIN ਚਾਹੀਦਾ", "OpenLock — PIN erforderlich", "OpenLock — PIN diperlukan", "OpenLock — PIN అవసరం");
            m["error_wait"] = Row("Çok fazla deneme. Lütfen bekle.", "Too many attempts. Please wait.", "尝试过多，请稍候。", "बहुत अधिक प्रयास। प्रतीक्षा करें।", "Demasiados intentos. Espera.", "Trop de tentatives. Patientez.", "محاولات كثيرة. انتظر.", "অনেক চেষ্টা। অপেক্ষা করুন.", "Muitas tentativas. Aguarde.", "Слишком много попыток. Подождите.", "試行回数超過。お待ちください。", "ਬਹੁਤ ਕੋਸ਼ਿਸ਼। ਉਡੀਕ ਕਰੋ।", "Zu viele Versuche. Bitte warten.", "Terlalu banyak percobaan. Tunggu.", "చాలా ప్రయత్నాలు. వేచి ఉండండి.");
            m["error_use_keys"] = Row("Klavye veya aşağıdaki tuşları kullan.", "Use the keyboard or the keys below.", "使用键盘或下方按键。", "कीबोर्ड या नीचे की कुंजी।", "Usa el teclado o las teclas.", "Clavier ou touches ci-dessous.", "استخدم لوحة المفاتيح أو الأزرار.", "কীবোর্ড বা নিচের বোতাম।", "Use o teclado ou os botões.", "Клавиатура или кнопки ниже.", "キーボードまたは下のキー。", "ਕੀ-ਬੋਰਡ ਜਾਂ ਹੇਠਾਂ ਬਟਨ।", "Tastatur oder Tasten unten.", "Gunakan keyboard atau tombol.", "కీబోర్డ్ లేదా క్రింది బటన్లు.");
            m["error_many_wait"] = Row("Çok fazla deneme. {0} sn bekle.", "Too many attempts. Wait {0}s.", "尝试过多。等待 {0} 秒。", "बहुत प्रयास। {0} सेकंड।", "Demasiados intentos. Espera {0}s.", "Trop de tentatives. {0}s.", "محاولات كثيرة. {0} ث.", "অনেক চেষ্টা। {0} সে.", "Muitas tentativas. {0}s.", "Слишком много попыток. {0} с.", "試行超過。{0} 秒待機。", "ਬਹੁਤ ਕੋਸ਼ਿਸ਼। {0} ਸਕਿੰਟ।", "Zu viele Versuche. {0}s.", "Terlalu banyak. Tunggu {0}d.", "చాలా ప్రయత్నాలు. {0} సె.");
            m["try_again"] = Row("Tekrar deneyebilirsin.", "You can try again.", "可以再试。", "फिर कोशिश करें।", "Puedes intentar de nuevo.", "Vous pouvez réessayer.", "يمكنك المحاولة مجدداً.", "আবার চেষ্টা করুন.", "Pode tentar novamente.", "Можно повторить.", "再試行できます。", "ਦੁਬਾਰਾ ਕੋਸ਼ਿਸ਼ ਕਰੋ।", "Erneut versuchen.", "Coba lagi.", "మళ్ళీ ప్రయత్నించండి.");
            m["checking"] = Row("Kontrol ediliyor…", "Checking…", "正在验证…", "जाँच हो रही…", "Comprobando…", "Vérification…", "جاري التحقق…", "যাচাই হচ্ছে…", "Verificando…", "Проверка…", "確認中…", "ਜਾਂਚ…", "Prüfe…", "Memeriksa…", "తనిఖీ…");
            m["unlocking"] = Row("Kilit açılıyor…", "Unlocking…", "正在解锁…", "खुल रहा…", "Desbloqueando…", "Déverrouillage…", "جاري الفتح…", "খোলা হচ্ছে…", "Desbloqueando…", "Разблокировка…", "解除中…", "ਖੁਲ ਰਿਹਾ…", "Entsperre…", "Membuka…", "తెరుస్తోంది…");
            m["pin_wrong"] = Row("PIN yanlış. Tekrar dene.", "Wrong PIN. Try again.", "PIN 错误。请重试。", "गलत PIN। फिर कोशिश करें।", "PIN incorrecto. Reintenta.", "PIN incorrect. Réessayez.", "الرقم خاطئ. أعد المحاولة.", "ভুল PIN। আবার চেষ্টা.", "PIN incorreto. Tente de novo.", "Неверный PIN. Повторите.", "PIN が違います。", "ਗਲਤ PIN। ਦੁਬਾਰਾ।", "Falsche PIN. Erneut.", "PIN salah. Coba lagi.", "తప్పు PIN. మళ్ళీ.");
            m["pin_verify_fail"] = Row("PIN doğrulanamadı. Windows kilidi istendi.", "PIN could not be verified. Windows lock requested.", "无法验证 PIN。已请求 Windows 锁定。", "PIN सत्यापित नहीं। Windows लॉक।", "No se verificó el PIN. Bloqueo Windows.", "PIN non vérifié. Verrou Windows.", "تعذر التحقق. طُلب قفل Windows.", "PIN যাচাই হয়নি। Windows লক.", "PIN não verificado. Bloqueio Windows.", "PIN не проверен. Запрошена блокировка Windows.", "PIN を確認できません。Windows ロック。", "PIN ਜਾਂਚ ਨਹੀਂ। Windows ਲਾਕ।", "PIN nicht verifiziert. Windows-Sperre.", "PIN tidak diverifikasi. Kunci Windows.", "PIN ధృవీకరించలేకపోయింది. Windows లాక్.");
            m["win_overlay_fail"] = Row("Windows kilidi başlatılamadı; şeffaf koruma sürüyor.", "Windows lock failed; transparent guard continues.", "Windows 锁定失败；透明保护继续。", "Windows लॉक विफल; सुरक्षा जारी।", "Falló Windows; protección transparente sigue.", "Échec Windows; protection transparente active.", "فشل Windows؛ الحماية الشفافة مستمرة.", "Windows ব্যর্থ; সুরক্ষা চলছে.", "Falha Windows; proteção transparente continua.", "Сбой Windows; прозрачная защита продолжается.", "Windows ロック失敗。透明保護継続。", "Windows ਅਸਫਲ; ਸੁਰੱਖਿਆ ਜਾਰੀ।", "Windows-Sperre fehlgeschlagen; Schutz läuft.", "Kunci Windows gagal; perlindungan lanjut.", "Windows విఫలం; రక్షణ కొనసాగుతోంది.");
            m["status_demo_done"] = Row("Deneme tamamlandı · Kontrol tekrar sende", "Trial finished · You're in control again", "试用结束 · 控制权归还", "ट्रायल समाप्त · नियंत्रण आपके पास", "Prueba terminada · Control de vuelta", "Essai terminé · Contrôle rendu", "انتهت التجربة · التحكم لديك", "ট্রায়াল শেষ · নিয়ন্ত্রণ ফিরেছে", "Teste concluído · Controle de volta", "Проба завершена · Контроль у вас", "試用終了 · 操作可能", "ਟ੍ਰਾਇਲ ਪੂਰਾ · ਕੰਟਰੋਲ ਵਾਪਸ", "Test beendet · Kontrolle zurück", "Uji coba selesai · Kendali kembali", "ట్రయల్ పూర్తి · నియంత్రణ మీకు");
            m["status_unlocked"] = Row("Kilit açıldı · Kontrol tekrar sende", "Unlocked · You're in control again", "已解锁 · 控制权归还", "खुल गया · नियंत्रण आपके पास", "Desbloqueado · Control de vuelta", "Déverrouillé · Contrôle rendu", "تم الفتح · التحكم لديك", "খোলা · নিয়ন্ত্রণ ফিরেছে", "Desbloqueado · Controle de volta", "Разблокировано · Контроль у вас", "解除 · 操作可能", "ਖੁਲ੍ਹਿਆ · ਕੰਟਰੋਲ ਵਾਪਸ", "Entsperrt · Kontrolle zurück", "Terbuka · Kendali kembali", "తెరిచారు · నియంత్రణ మీకు");
            m["btn_win_lock_prompt"] = Row("Windows kilidi (Win + L)", "Windows lock (Win + L)", "Windows 锁定 (Win + L)", "Windows लॉक (Win + L)", "Bloqueo Windows (Win + L)", "Verrou Windows (Win + L)", "قفل Windows (Win + L)", "Windows লক (Win + L)", "Bloqueio Windows (Win + L)", "Блокировка Windows (Win + L)", "Windows ロック (Win + L)", "Windows ਲਾਕ (Win + L)", "Windows-Sperre (Win + L)", "Kunci Windows (Win + L)", "Windows లాక్ (Win + L)");
            m["hide_prompt"] = Row("Görüntüye dön · ESC", "Back to screen · ESC", "返回画面 · ESC", "स्क्रीन पर · ESC", "Volver · ESC", "Retour écran · ESC", "العودة · ESC", "স্ক্রিনে · ESC", "Voltar · ESC", "К экрану · ESC", "画面へ · ESC", "ਸਕ੍ਰੀਨ · ESC", "Zurück · ESC", "Kembali · ESC", "స్క్రీన్ · ESC");
            m["lock_info"] = Row("İşlemler arka planda devam ediyor.", "Work continues in the background.", "后台任务继续。", "पृष्ठभूमि में काम जारी।", "El trabajo continúa en segundo plano.", "Les tâches continuent en arrière-plan.", "المهام تستمر في الخلفية.", "পটভূমিতে কাজ চলছে.", "O trabalho continua em segundo plano.", "Работа продолжается в фоне.", "バックグラウンドで継続。", "ਪਿਛੋਕੜ ਵਿੱਚ ਕੰਮ ਜਾਰੀ।", "Arbeit läuft im Hintergrund weiter.", "Pekerjaan berlanjut di latar.", "పని నేపథ్యంలో కొనసాగుతుంది.");
            m["key_del"] = Row("Sil", "Del", "删除", "हटाएँ", "Borr", "Suppr", "مسح", "মুছুন", "Apag", "Удал", "削除", "ਮਿਟਾਓ", "Entf", "Hapus", "తొలగਿ");
            m["key_open"] = Row("Aç", "Open", "解锁", "खोलें", "Abrir", "Ouvrir", "فتح", "খুলুন", "Abrir", "Откр", "解除", "ਖੋਲ੍ਹੋ", "Öffn", "Buka", "తెరవ");
            m["pin_dots"] = Row("PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN", "PIN");
            m["shield_title"] = Row("OpenLock — şeffaf koruma", "OpenLock — transparent guard", "OpenLock — 透明保护", "OpenLock — पारदर्शी", "OpenLock — protección transparente", "OpenLock — protection transparente", "OpenLock — حماية شفافة", "OpenLock — স্বচ্ছ সুরক্ষা", "OpenLock — proteção transparente", "OpenLock — прозрачная защита", "OpenLock — 透明保護", "OpenLock — ਪਾਰਦਰਸ਼ੀ", "OpenLock — transparenter Schutz", "OpenLock — pelindung transparan", "OpenLock — పారదర్శక రక్షణ");
            m["activity_header"] = Row("Son 3 kilitleme kaydı", "Last 3 lock session logs", "最近 3 次锁定记录", "पिछले 3 लॉक लॉग", "Últimas 3 sesiones", "3 derniers verrouillages", "آخر 3 جلسات قفل", "শেষ ৩টি লক লগ", "Últimas 3 sessões", "Последние 3 сессии", "直近 3 回のロック", "ਪਿਛਲੇ 3 ਲਾਕ ਲੌਗ", "Letzte 3 Sperr-Protokolle", "3 log kunci terakhir", "చివరి 3 లాక్ లాగ్‌లు");
            m["log_empty"] = Row("Henüz kilitleme kaydı yok.", "No lock session logs yet.", "尚无记录。", "अभी कोई लॉग नहीं।", "Sin registros aún.", "Aucun journal pour l'instant.", "لا سجلات بعد.", "এখনও কোনো লগ নেই।", "Nenhum registro ainda.", "Пока нет записей.", "まだ記録がありません。", "ਅਜੇ ਲੌਗ ਨਹੀਂ।", "Noch keine Protokolle.", "Belum ada log.", "ఇంకా లాగ్‌లు లేవు.");
            m["log_session_title"] = Row("#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}", "#{0} · {1} · {2}");
            m["log_session_stats"] = Row("Fare: {0} · Klavye: {1} · Yanlış PIN: {2}", "Mouse: {0} · Keyboard: {1} · Wrong PIN: {2}", "鼠标: {0} · 键盘: {1} · 错误 PIN: {2}", "माउस: {0} · कीबोर्ड: {1} · गलत PIN: {2}", "Ratón: {0} · Teclado: {1} · PIN mal: {2}", "Souris: {0} · Clavier: {1} · PIN faux: {2}", "فأرة: {0} · لوحة: {1} · PIN خاطئ: {2}", "মাউস: {0} · কীবোর্ড: {1} · ভুল PIN: {2}", "Mouse: {0} · Teclado: {1} · PIN errado: {2}", "Мышь: {0} · Клавиатура: {1} · Неверный PIN: {2}", "マウス: {0} · キーボード: {1} · 誤PIN: {2}", "ਮਾਊਸ: {0} · ਕੀ-ਬੋਰਡ: {1} · ਗਲਤ PIN: {2}", "Maus: {0} · Tastatur: {1} · Falsche PIN: {2}", "Mouse: {0} · Keyboard: {1} · PIN salah: {2}", "మౌస్: {0} · కీబోర్డ్: {1} · తప్పు PIN: {2}");
            m["log_active"] = Row("aktif", "active", "进行中", "सक्रिय", "activa", "actif", "نشط", "সক্রিয়", "ativa", "активна", "アクティブ", "ਸਰਗਰਮ", "aktiv", "aktif", "యాక్టివ్");
            m["log_demo"] = Row("deneme", "trial", "试用", "ट्रायल", "prueba", "essai", "تجربة", "ট্রায়াল", "teste", "проба", "試用", "ਟ੍ਰਾਇਲ", "Test", "uji", "ట్రయల్");
            m["log_live"] = Row("canlı", "live", "实时", "लाइव", "vivo", "direct", "مباشر", "লাইভ", "ao vivo", "живой", "ライブ", "ਲਾਈਵ", "live", "live", "లైవ్");
            m["log_lock_start"] = Row("Kilit başladı", "Lock started", "开始锁定", "लॉक शुरू", "Bloqueo iniciado", "Verrouillage démarré", "بدء القفل", "লক শুরু", "Bloqueio iniciado", "Блокировка начата", "ロック開始", "ਲਾਕ ਸ਼ੁਰੂ", "Sperre gestartet", "Kunci dimulai", "లాక్ ప్రారంభం");
            m["log_unlocked"] = Row("PIN doğru — kilit açıldı", "Correct PIN — unlocked", "PIN 正确 — 已解锁", "सही PIN — खुला", "PIN correcto — abierto", "PIN correct — déverrouillé", "PIN صحيح — فُتح", "সঠিক PIN — খোলা", "PIN correto — desbloqueado", "Верный PIN — открыто", "PIN 一致 — 解除", "ਸਹੀ PIN — ਖੁਲ੍ਹਿਆ", "Richtige PIN — entsperrt", "PIN benar — terbuka", "సరైన PIN — తెరిచారు");
            m["log_lock_end"] = Row("Kilit sonlandı", "Lock ended", "锁定结束", "लॉक समाप्त", "Bloqueo terminado", "Verrouillage terminé", "انتهى القفل", "লক শেষ", "Bloqueio encerrado", "Блокировка завершена", "ロック終了", "ਲਾਕ ਖਤਮ", "Sperre beendet", "Kunci berakhir", "లాక్ ముగిసింది");
            m["log_mouse"] = Row("Fare hareketi", "Mouse activity", "鼠标活动", "माउस गतिविधि", "Actividad del ratón", "Activité souris", "حركة الفأرة", "মাউস সক্রিয়", "Atividade do mouse", "Активность мыши", "マウス操作", "ਮਾਊਸ ਗਤੀਵਿਧੀ", "Mausaktivität", "Aktivitas mouse", "మౌస్ కార్యకలాపం");
            m["log_keyboard"] = Row("Klavye girişi", "Keyboard activity", "键盘活动", "कीबोर्ड गतिविधि", "Actividad del teclado", "Activité clavier", "إدخال لوحة المفاتيح", "কীবোর্ড সক্রিয়", "Atividade do teclado", "Активность клавиатуры", "キーボード操作", "ਕੀ-ਬੋਰਡ ਗਤੀਵਿਧੀ", "Tastaturaktivität", "Aktivitas keyboard", "కీబోర్డ్ కార్యకలాపం");
            m["log_keys"] = Row("Tuşlar", "Keys", "按键", "कुंजी", "Teclas", "Touches", "مفاتيح", "কী", "Teclas", "Клавиши", "キー", "ਕੁੰਜੀਆਂ", "Tasten", "Tombol", "కీలు");
            m["log_wrong_pin"] = Row("Yanlış PIN", "Wrong PIN", "PIN 错误", "गलत PIN", "PIN incorrecto", "PIN incorrect", "PIN خاطئ", "ভুল PIN", "PIN incorreto", "Неверный PIN", "PIN 誤り", "ਗਲਤ PIN", "Falsche PIN", "PIN salah", "తప్పు PIN");
            m["log_wrong_pin_try"] = Row("Yanlış PIN girişi", "Wrong PIN entry", "错误 PIN 输入", "गलत PIN प्रयास", "Intento de PIN incorrecto", "Tentative de PIN incorrecte", "محاولة PIN خاطئة", "ভুল PIN প্রচেষ্টা", "Tentativa de PIN incorreto", "Неверный ввод PIN", "誤った PIN 入力", "ਗਲਤ PIN ਕੋਸ਼ਿਸ਼", "Falsche PIN-Eingabe", "Percobaan PIN salah", "తప్పు PIN ప్రయత్నం");
            m["demo_badge_title"] = Row("OpenLock — deneme", "OpenLock — trial", "OpenLock — 试用", "OpenLock — ट्रायल", "OpenLock — prueba", "OpenLock — essai", "OpenLock — تجربة", "OpenLock — ট্রায়াল", "OpenLock — teste", "OpenLock — проба", "OpenLock — 試用", "OpenLock — ਟ੍ਰਾਇਲ", "OpenLock — Test", "OpenLock — uji coba", "OpenLock — ట్రయల్");
            return m;
        }
    }
}