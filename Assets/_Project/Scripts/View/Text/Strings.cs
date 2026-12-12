using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tide.View
{
    public enum GameLang { Ar = 0, Tr = 1, En = 2 }

    public static class Strings
    {
        const string PrefKey = "TideLang";
        static GameLang? _lang;
        public static event Action Changed;

        public static GameLang Current
        {
            get
            {
                if (!_lang.HasValue)
                    _lang = (GameLang)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
                return _lang.Value;
            }
            set
            {
                _lang = value;
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool Arabic
        {
            get => Current == GameLang.Ar;
            set => Current = value ? GameLang.Ar : GameLang.En;
        }

        public static string LangCode => Current switch
        {
            GameLang.Ar => "AR",
            GameLang.Tr => "TR",
            _ => "EN"
        };

        public static void CycleLang()
        {
            Current = (GameLang)(((int)Current + 1) % 3);
        }

        static readonly Dictionary<string, (string ar, string tr, string en)> Table = new Dictionary<string, (string, string, string)>
        {
            ["level"] = ("المرحلة", "Seviye", "Level"),
            ["moves"] = ("الحركات", "Hamle", "Moves"),
            ["score"] = ("النقاط", "Puan", "Score"),
            ["tide"] = ("المد", "Gelgit", "Tide"),
            ["treasure"] = ("الكنوز", "Hazine", "Treasure"),
            ["skip"] = ("تخطي", "Atla", "Skip"),
            ["win.title"] = ("وصل المد!", "Gelgit Yükseldi!", "The tide is in!"),
            ["win.treasure"] = ("لقيت كل الكنوز!", "Tüm Hazineler Bulundu!", "All treasure found!"),
            ["win.score"] = ("النقاط", "Puan", "Score"),
            ["win.next"] = ("المرحلة الجاية", "Sonraki Seviye", "Next level"),
            ["win.again"] = ("العب مرة تانية", "Tekrar Oyna", "Play again"),
            ["out.title"] = ("خلصت الحركات", "Hamle Bitti", "Out of moves"),
            ["out.body"] = ("بدك تكمل؟", "Devam etmek ister misin?", "Keep going?"),
            ["out.more"] = ("+5 حركات (اعلان)", "+5 Hamle (Reklam)", "+5 moves (Ad)"),
            ["out.retry"] = ("جرب من جديد", "Tekrar Dene", "Try again"),
            ["map.title"] = ("مملكة الاعماق", "Derin Krallık", "Ocean Tide Match"),
            ["region.1"] = ("خليج المرجان", "Mercan Koyu", "Coral Bay"),
            ["region.2"] = ("السفينة الغارقة", "Batık Gemi", "Sunken Ship"),
            ["region.3"] = ("كهوف الكريستال", "Kristal Mağaralar", "Crystal Caves"),
            ["region.4"] = ("بحيرة قناديل البحر", "Denizanası Lagünü", "Jellyfish Lagoon"),
            ["region.5"] = ("المحيط العميق", "Derin Okyanus", "Deep Ocean"),
            ["region.6"] = ("الشعاب البركانية", "Volkanik Resif", "Volcanic Reef"),
            ["region.7"] = ("الهاوية المتجمدة", "Donmuş Uçurum", "Frozen Abyss"),
            ["chapter.n"] = ("الفصل", "Bölüm", "Chapter"),
            ["chapter.1"] = ("الفصل 1: الشعاب المضيئة", "Bölüm 1: Işıltılı Resif", "Chapter 1: Sunlit Reef"),
            ["chapter.2"] = ("الفصل 2: كهوف اللؤلؤ", "Bölüm 2: İnci Mağaraları", "Chapter 2: Pearl Caverns"),
            ["chapter.3"] = ("الفصل 3: مملكة الاعماق", "Bölüm 3: Derin Krallık", "Chapter 3: Deep Kingdom"),
            ["shop"] = ("المتجر", "Mağaza", "Shop"),
            ["missions"] = ("المهام", "Görevler", "Quests"),
            ["daily"] = ("كنز اليوم", "Günlük Sandık", "Daily Chest"),
            ["claim"] = ("استلم!", "Al!", "Claim!"),
            ["claimed"] = ("تم الاستلام!", "Alındı!", "Claimed!"),
            ["owned"] = ("مملوك", "Sahipsin", "Owned"),
            ["close"] = ("اغلاق", "Kapat", "Close"),

            // Missions
            ["missions.title"] = ("المهام اليومية", "Günlük Görevler", "Daily Quests"),
            ["m.0"] = ("طابق 45 كائن بحري (+120 عملة)", "45 deniz canlısı eşle (+120 Altın)", "Match 45 sea tiles (+120 Coins)"),
            ["m.1"] = ("اربح مرحلتين (+150 عملة + طوربيد)", "2 seviye kazan (+150 Altın + Torpido)", "Win 2 levels (+150 Coins + Torpedo)"),
            ["m.2"] = ("استخدم سلاحين (+100 عملة + لؤلؤة)", "2 silah kullan (+100 Altın + İnci)", "Use 2 weapons (+100 Coins + Wand)"),

            // Store sections (Coins + Permanent Upgrades + Real-Money IAP)
            ["shop.sec.upgrades"] = ("ميزات قوية بالعملات", "Altınla Güç Yükseltmeleri", "Coin Power Upgrades"),
            ["shop.sec.weapons"] = ("شراء الاسلحة بالعملات", "Altınla Silah Satın Al", "Buy Weapons with Coins"),
            ["shop.sec.iap"] = ("متجر العملات والباقات", "Altın & VIP Paketleri", "Coins & VIP Store"),
            ["shop.up.fever"] = ("شحن سوبر مضاعف 2x - 350 عملة", "2x Süper Dalga Şarjı - 350 Altın", "2x Super Wave Charge - 350 Coins"),
            ["shop.up.moves"] = ("+3 حركات بكل مرحلة - 500 عملة", "Her Seviye +3 Hamle - 500 Altın", "+3 Bonus Moves Always - 500 Coins"),
            ["shop.up.crown"] = ("تاج الملك الذهبي - 400 عملة", "Altın Kral Tacı - 400 Altın", "Royal Golden Crown - 400 Coins"),
            ["shop.w.hammer"] = ("مطرقة المرجان x1 - 60 عملة", "Mercan Çekici x1 - 60 Altın", "Coral Hammer x1 - 60 Coins"),
            ["shop.w.torpedo"] = ("طوربيد الاعماق x1 - 90 عملة", "Derin Torpido x1 - 90 Altın", "Ocean Torpedo x1 - 90 Coins"),
            ["shop.w.bomb"] = ("قنبلة الدوامة x1 - 85 عملة", "Girdap Bombası x1 - 85 Altın", "Whirlpool Bomb x1 - 85 Coins"),
            ["shop.w.nova"] = ("عصا اللؤلؤ x1 - 110 عملة", "İnci Asası x1 - 110 Altın", "Pearl Wand x1 - 110 Coins"),
            ["shop.starter"] = ("حزمة البداية: 1000 عملة + ادوات + لؤلؤ ($0.99)", "Başlangıç Paketi: 1000 Altın + Her Araçtan 2 + 10 İnci ($0.99)", "Starter Pack: 1000 Coins + 2 of each tool + 10 Pearls ($0.99)"),
            ["shop.starter.done"] = ("حزمة البداية (تم الشراء)", "Başlangıç Paketi (Alındı)", "Starter Pack (owned)"),
            ["shop.pearls50"] = ("كيس لؤلؤ +50 ($1.99)", "İnci Kesesi +50 ($1.99)", "Pearl Pouch +50 ($1.99)"),
            ["shop.sec.pearls"] = ("اللؤلؤ", "İnciler", "Pearls"),
            ["shop.pearlchest"] = ("صندوق اللؤلؤ: 1 من كل اداة - 15 لؤلؤة", "İnci Sandığı: Her Araçtan 1 - 15 İnci", "Pearl Chest: 1 of each tool - 15 Pearls"),
            ["shop.pearls.have"] = ("عندك لؤلؤ:", "İncilerin:", "Your pearls:"),
            ["shop.restore"] = ("استرجاع المشتريات", "Satın Alımları Geri Yükle", "Restore Purchases"),
            ["shop.soon"] = ("(قريبا)", "(yakında)", "(soon)"),
            ["shop.w.shuffle"] = ("دوامة الخلط - 50 عملة", "Karıştırma Girdabı - 50 Altın", "Whirlpool Shuffle - 50 Coins"),
            ["shop.w.fish"] = ("السلحفاة المساعدة - 100 عملة", "Yardımcı Kaplumbağa - 100 Altın", "Helper Turtle - 100 Coins"),
            ["shop.w.moves"] = ("+5 حركات - 120 عملة", "+5 Hamle - 120 Altın", "+5 Moves - 120 Coins"),
            ["lives.none"] = ("خلصت الارواح", "Canın Kalmadı", "Out of Lives"),
            ["lives.next"] = ("روح جديدة بعد", "Yeni can:", "Next life in"),
            ["lives.full"] = ("كاملة", "Dolu", "Full"),
            ["lives.refill"] = ("املأ الارواح - 5 لؤلؤ", "Canları Doldur - 5 İnci", "Refill Lives - 5 Pearls"),
            ["lives.ad"] = ("+1 روح (اعلان)", "+1 Can (Reklam)", "+1 Life (Ad)"),
            ["lives.lost"] = ("خسرت روح", "Bir can kaybettin", "You lost a life"),
            ["starchest"] = ("صندوق النجوم!", "Yıldız Sandığı!", "Star Chest!"),
            ["starchest.body"] = ("+200 عملة + لؤلؤة + اداة", "+200 Altın + İnci + Araç", "+200 Coins + Pearl + Tool"),
            ["starchest.next"] = ("صندوق النجوم الجاي:", "Sonraki yıldız sandığı:", "Next star chest:"),
            ["settings"] = ("الاعدادات", "Ayarlar", "Settings"),
            ["set.sound"] = ("الاصوات", "Sesler", "Sound"),
            ["set.music"] = ("الموسيقى", "Müzik", "Music"),
            ["set.vibe"] = ("الاهتزاز", "Titreşim", "Vibration"),
            ["set.lang"] = ("اللغة", "Dil", "Language"),
            ["on"] = ("شغال", "Açık", "On"),
            ["off"] = ("مطفي", "Kapalı", "Off"),
            ["shop.pack"] = ("حزمة 4 اسلحة - 240 عملة", "4'lü Silah Paketi - 240 Altın", "4-Weapon Bundle - 240 Coins"),
            ["shop.ad"] = ("+100 عملة + حربة (اعلان مجاني)", "+100 Altın + Torpido (Ücretsiz)", "+100 Coins + Torpedo (Free Ad)"),
            ["shop.coins600"] = ("كيس عملات +600 ($0.99)", "Altın Kesesi +600 ($0.99)", "Coin Pouch +600 ($0.99)"),
            ["shop.coins2200"] = ("صندوق +2200 عملة + 8 اسلحة ($2.99)", "Sandık +2200 Altın + 8 Silah ($2.99)", "Chest +2200 Coins + 8 Weapons ($2.99)"),
            ["shop.noads"] = ("ازالة كل الاعلانات ($2.99)", "Tüm Reklamları Kaldır ($2.99)", "Remove All Ads ($2.99)"),
            ["shop.noads.done"] = ("تمت ازالة الاعلانات", "Reklamlar Kaldırıldı", "Ads Removed"),
            ["shop.hero"] = ("باقة VIP: +5000 + كل الميزات ($4.99)", "VIP Paket: +5000 + Tüm Güçler ($4.99)", "VIP Captain: +5000 + All Upgrades ($4.99)"),

            // Clear onboarding missions & tutorial hints
            ["mission.liquid"] = ("طابق بجانب المحار المضيء لرفع المد للقمة!", "Gelgiti yükseltmek için parlayan istiridye yanında eşle!", "Match next to glowing Clams to raise the Tide!"),
            ["mission.treasure"] = ("اكسر الصخور لتحرير الكنوز!", "Hazineleri açmak için kayaları kır!", "Break Coral Rocks to free Treasures!"),
            ["mission.score"] = ("طابق 3 كائنات بحرية لجمع النقاط!", "Hedef puana ulaşmak için 3 canlıyı eşle!", "Match 3 sea creatures to reach the target score!"),
            ["tut.swipe"] = ("اسحب الكائنات المضيئة للمطابقة!", "Eşleştirmek için parlayan taşları kaydır!", "Swipe the glowing creatures to match!"),
            ["w.hammer"] = ("مطرقة المرجان: اضغط على اي قطعة او صخرة او محارة!", "Mercan Çekici: Herhangi bir taşa veya kayaya dokun!", "Coral Hammer: Tap any tile, rock, or clam!"),
            ["w.torpedo"] = ("حربة الاعماق: اضغط لتطلق الحربة على صف وعمود كاملين!", "Derin Zıpkını: Tüm satır ve sütunu vur!", "Deep Harpoon: Tap to strike a full row & column!"),
            ["w.bomb"] = ("قنبلة الدوامة: اضغط لتفجير منطقة 3x3!", "Girdap Bombası: 3x3 alanı patlatmak için dokun!", "Whirlpool Bomb: Tap to blast a 3x3 area!"),
            ["w.nova"] = ("عصا اللؤلؤ: اضغط على اي كائن لمسح لونه بالكامل!", "İnci Asası: Aynı renkteki tüm taşları temizle!", "Pearl Wand: Tap any creature to clear its color!"),
            ["fever.charge"] = ("شحن موجة السوبر", "SÜPER DALGA ŞARJI", "SUPER WAVE CHARGE"),
            ["fever.ready"] = ("موجة السوبر جاهزة! اضغط للتفجير!", "SÜPER DALGA HAZIR! DOKUN!", "SUPER WAVE READY! TAP TO BLAST!"),
            ["praise.1"] = ("حلو!", "Güzel!", "Nice!"),
            ["praise.2"] = ("رائع! x2", "Harika! x2", "Great! x2"),
            ["praise.3"] = ("موجة عملاقة! x3", "Dev Dalga! x3", "Tidal Wave! x3"),
            ["praise.4"] = ("خرافي! x4", "Efsane! x4", "Legendary! x4"),

            // Lucky Spin Wheel & Ranks
            ["wheel.title"] = ("عجلة الحظ اليومية", "Günlük Şans Çarkı", "Lucky Spin Wheel"),
            ["wheel.spin"] = ("لف العجلة مجاناً!", "ÜCRETSİZ ÇEVİR!", "FREE SPIN!"),
            ["wheel.ad"] = ("لفة اضافية (اعلان)", "Ekstra Çevirme (Reklam)", "Extra Spin (Ad)"),
            ["wheel.won"] = ("ربحت:", "Kazandın:", "You Won:"),
            ["rank.1"] = ("غواص مبتدئ", "Resif Dalgıcı", "Reef Diver"),
            ["rank.2"] = ("حارس الشعاب", "Mercan Muhafızı", "Coral Guardian"),
            ["rank.3"] = ("بطل اللؤلؤ", "İnci Şampiyonu", "Pearl Champion"),
            ["rank.4"] = ("سيد الاعماق", "Derinlik Efendisi", "Ocean Master"),
        };

        public static string Raw(string key) => Table.TryGetValue(key, out var v)
            ? (Current == GameLang.Ar ? v.ar : Current == GameLang.Tr ? v.tr : v.en)
            : key;

        public static string T(string key) => Show(Raw(key));
        public static string Show(string s) => Current == GameLang.Ar ? ArabicShaper.Shape(s) : s;

        static Font _title, _body, _numbers;
        // Use Cairo-Bold for Turkish titles so all Turkish glyphs (ğ, ş, ı, İ, ç, ö, ü) render crisply!
        public static Font TitleFont => Current == GameLang.Tr
            ? BodyFont
            : (_title ??= Load("Fonts/Lalezar-Regular"));
        public static Font BodyFont => _body ??= Load("Fonts/Cairo-Bold");
        public static Font NumberFont => _numbers ??= Load("Fonts/BalooBhaijaan2-ExtraBold");

        static Font Load(string path) => Resources.Load<Font>(path) ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
