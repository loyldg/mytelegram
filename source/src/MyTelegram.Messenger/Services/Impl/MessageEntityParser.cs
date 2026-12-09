using System.Collections.Frozen;
using System.Globalization;
using System.Text;

namespace MyTelegram.Messenger.Services.Impl;

public interface IMessageEntityParser
{
    List<IMessageEntity>? Parse(string text);
}

public class MessageEntityParser : IMessageEntityParser, ITransientDependency
{
    private static readonly FrozenSet<string> ValidShortUsernames =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "gif", "nft", "pic", "ufc", "vid" }
            .ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    private static readonly char[] BadPathEndChars = ['.', ':', ';', ',', '(', '\'', '?', '!', '`'];

    private static readonly FrozenSet<string> CommonTlds = new HashSet<string>(StringComparer.Ordinal)
    {
        "aaa", "aarp", "abb", "abbott", "abbvie", "abc", "able", "abogado", "abudhabi", "ac", "academy", "accenture",
        "accountant", "accountants", "aco", "actor", "ad", "ads", "adult", "ae", "aeg", "aero", "aetna", "af", "afl",
        "africa", "ag", "agakhan", "agency", "ai", "aig", "airbus", "airforce", "airtel", "akdn", "al", "alibaba",
        "alipay", "allfinanz", "allstate", "ally", "alsace", "alstom", "am", "amazon", "americanexpress",
        "americanfamily", "amex", "amfam", "amica", "amsterdam", "analytics", "android", "anquan", "anz", "ao", "aol",
        "apartments", "app", "apple", "aq", "aquarelle", "ar", "arab", "aramco", "archi", "army", "arpa", "art", "arte",
        "as", "asda", "asia", "associates", "at", "athleta", "attorney", "au", "auction", "audi", "audible", "audio",
        "auspost", "author", "auto", "autos", "aw", "aws", "ax", "axa", "az", "azure", "ba", "baby", "baidu", "banamex",
        "band", "bank", "bar", "barcelona", "barclaycard", "barclays", "barefoot", "bargains", "baseball", "basketball",
        "bauhaus", "bayern", "bb", "bbc", "bbt", "bbva", "bcg", "bcn", "bd", "be", "beats", "beauty", "beer", "bentley",
        "berlin", "best", "bestbuy", "bet", "bf", "bg", "bh", "bharti", "bi", "bible", "bid", "bike", "bing", "bingo",
        "bio", "biz", "bj", "black", "blackfriday", "blockbuster", "blog", "bloomberg", "blue", "bm", "bms", "bmw", "bn",
        "bnpparibas", "bo", "boats", "boehringer", "bofa", "bom", "bond", "boo", "book", "booking", "bosch", "bostik",
        "boston", "bot", "boutique", "box", "br", "bradesco", "bridgestone", "broadway", "broker", "brother", "brussels",
        "bs", "bt", "build", "builders", "business", "buy", "buzz", "bv", "bw", "by", "bz", "bzh", "ca", "cab", "cafe",
        "cal", "call", "calvinklein", "cam", "camera", "camp", "canon", "capetown", "capital", "capitalone", "car",
        "caravan", "cards", "care", "career", "careers", "cars", "casa", "case", "cash", "casino", "cat", "catering",
        "catholic", "cba", "cbn", "cbre", "cc", "cd", "center", "ceo", "cern", "cf", "cfa", "cfd", "cg", "ch", "chanel",
        "channel", "charity", "chase", "chat", "cheap", "chintai", "christmas", "chrome", "church", "ci", "cipriani",
        "circle", "cisco", "citadel", "citi", "citic", "city", "ck", "cl", "claims", "cleaning", "click", "clinic",
        "clinique", "clothing", "cloud", "club", "clubmed", "cm", "cn", "co", "coach", "codes", "coffee", "college",
        "cologne", "com", "commbank", "community", "company", "compare", "computer", "comsec", "condos", "construction",
        "consulting", "contact", "contractors", "cooking", "cool", "coop", "corsica", "country", "coupon", "coupons",
        "courses", "cpa", "cr", "credit", "creditcard", "creditunion", "cricket", "crown", "crs", "cruise", "cruises",
        "cu", "cuisinella", "cv", "cw", "cx", "cy", "cymru", "cyou", "cz", "dabur", "dad", "dance", "data", "date",
        "dating", "datsun", "day", "dclk", "dds", "de", "deal", "dealer", "deals", "degree", "delivery", "dell",
        "deloitte", "delta", "democrat", "dental", "dentist", "desi", "design", "dev", "dhl", "diamonds", "diet",
        "digital", "direct", "directory", "discount", "discover", "dish", "diy", "dj", "dk", "dm", "dnp", "do", "docs",
        "doctor", "dog", "domains", "dot", "download", "drive", "dtv", "dubai", "dunlop", "dupont", "durban", "dvag",
        "dvr", "dz", "earth", "eat", "ec", "eco", "edeka", "edu", "education", "ee", "eg", "email", "emerck", "energy",
        "engineer", "engineering", "enterprises", "epson", "equipment", "er", "ericsson", "erni", "es", "esq", "estate",
        "et", "eu", "eurovision", "eus", "events", "exchange", "expert", "exposed", "express", "extraspace", "fage",
        "fail", "fairwinds", "faith", "family", "fan", "fans", "farm", "farmers", "fashion", "fast", "fedex", "feedback",
        "ferrari", "ferrero", "fi", "fidelity", "fido", "film", "final", "finance", "financial", "fire", "firestone",
        "firmdale", "fish", "fishing", "fit", "fitness", "fj", "fk", "flickr", "flights", "flir", "florist", "flowers",
        "fly", "fm", "fo", "foo", "food", "football", "ford", "forex", "forsale", "forum", "foundation", "fox", "fr",
        "free", "fresenius", "frl", "frogans", "frontier", "ftr", "fujitsu", "fun", "fund", "furniture", "futbol", "fyi",
        "ga", "gal", "gallery", "gallo", "gallup", "game", "games", "gap", "garden", "gay", "gb", "gbiz", "gd", "gdn",
        "ge", "gea", "gent", "genting", "george", "gf", "gg", "ggee", "gh", "gi", "gift", "gifts", "gives", "giving",
        "gl", "glass", "gle", "global", "globo", "gm", "gmail", "gmbh", "gmo", "gmx", "gn", "godaddy", "gold",
        "goldpoint", "golf", "goo", "goodyear", "goog", "google", "gop", "got", "gov", "gp", "gq", "gr", "grainger",
        "graphics", "gratis", "green", "gripe", "grocery", "group", "gs", "gt", "gu", "gucci", "guge", "guide",
        "guitars", "guru", "gw", "gy", "hair", "hamburg", "hangout", "haus", "hbo", "hdfc", "hdfcbank", "health",
        "healthcare", "help", "helsinki", "here", "hermes", "hiphop", "hisamitsu", "hitachi", "hiv", "hk", "hkt", "hm",
        "hn", "hockey", "holdings", "holiday", "homedepot", "homegoods", "homes", "homesense", "honda", "horse",
        "hospital", "host", "hosting", "hot", "hotels", "hotmail", "house", "how", "hr", "hsbc", "ht", "hu", "hughes",
        "hyatt", "hyundai", "ibm", "icbc", "ice", "icu", "id", "ie", "ieee", "ifm", "ikano", "il", "im", "imamat",
        "imdb", "immo", "immobilien", "in", "inc", "industries", "infiniti", "info", "ing", "ink", "institute",
        "insurance", "insure", "int", "international", "intuit", "investments", "io", "ipiranga", "iq", "ir", "irish",
        "is", "ismaili", "ist", "istanbul", "it", "itau", "itv", "jaguar", "java", "jcb", "je", "jeep", "jetzt",
        "jewelry", "jio", "jll", "jm", "jmp", "jnj", "jo", "jobs", "joburg", "jot", "joy", "jp", "jpmorgan", "jprs",
        "juegos", "juniper", "kaufen", "kddi", "ke", "kerryhotels", "kerrylogistics", "kerryproperties", "kfh", "kg",
        "kh", "ki", "kia", "kids", "kim", "kindle", "kitchen", "kiwi", "km", "kn", "koeln", "komatsu", "kosher", "kp",
        "kpmg", "kpn", "kr", "krd", "kred", "kuokgroup", "kw", "ky", "kyoto", "kz", "la", "lacaixa", "lamborghini",
        "lamer", "lancaster", "land", "landrover", "lanxess", "lasalle", "lat", "latino", "latrobe", "law", "lawyer",
        "lb", "lc", "lds", "lease", "leclerc", "lefrak", "legal", "lego", "lexus", "lgbt", "li", "lidl", "life",
        "lifeinsurance", "lifestyle", "lighting", "like", "lilly", "limited", "limo", "lincoln", "link", "lipsy", "live",
        "living", "lk", "llc", "llp", "loan", "loans", "locker", "locus", "lol", "london", "lotte", "lotto", "love",
        "lpl", "lplfinancial", "lr", "ls", "lt", "ltd", "ltda", "lu", "lundbeck", "luxe", "luxury", "lv", "ly", "ma",
        "madrid", "maif", "maison", "makeup", "man", "management", "mango", "map", "market", "marketing", "markets",
        "marriott", "marshalls", "mattel", "mba", "mc", "mckinsey", "md", "me", "med", "media", "meet", "melbourne",
        "meme", "memorial", "men", "menu", "merckmsd", "mg", "mh", "miami", "microsoft", "mil", "mini", "mint", "mit",
        "mitsubishi", "mk", "ml", "mlb", "mls", "mm", "mma", "mn", "mo", "mobi", "mobile", "moda", "moe", "moi", "mom",
        "monash", "money", "monster", "mormon", "mortgage", "moscow", "moto", "motorcycles", "mov", "movie", "mp", "mq",
        "mr", "ms", "msd", "mt", "mtn", "mtr", "mu", "museum", "music", "mv", "mw", "mx", "my", "mz", "na", "nab",
        "nagoya", "name", "navy", "nba", "nc", "ne", "nec", "net", "netbank", "netflix", "network", "neustar", "new",
        "news", "next", "nextdirect", "nexus", "nf", "nfl", "ng", "ngo", "nhk", "ni", "nico", "nike", "nikon", "ninja",
        "nissan", "nissay", "nl", "no", "nokia", "norton", "now", "nowruz", "nowtv", "np", "nr", "nra", "nrw", "ntt",
        "nu", "nyc", "nz", "obi", "observer", "office", "okinawa", "olayan", "olayangroup", "ollo", "om", "omega", "one",
        "ong", "onion", "onl", "online", "ooo", "open", "oracle", "orange", "org", "organic", "origins", "osaka",
        "otsuka", "ott", "ovh", "pa", "page", "panasonic", "paris", "pars", "partners", "parts", "party", "pay", "pccw",
        "pe", "pet", "pf", "pfizer", "pg", "ph", "pharmacy", "phd", "philips", "phone", "photo", "photography", "photos",
        "physio", "pics", "pictet", "pictures", "pid", "pin", "ping", "pink", "pioneer", "pizza", "pk", "pl", "place",
        "play", "playstation", "plumbing", "plus", "pm", "pn", "pnc", "pohl", "poker", "politie", "porn", "post", "pr",
        "pramerica", "praxi", "press", "prime", "pro", "prod", "productions", "prof", "progressive", "promo",
        "properties", "property", "protection", "pru", "prudential", "ps", "pt", "pub", "pw", "pwc", "py", "qa", "qpon",
        "quebec", "quest", "racing", "radio", "re", "read", "realestate", "realtor", "realty", "recipes", "red",
        "redstone", "redumbrella", "rehab", "reise", "reisen", "reit", "reliance", "ren", "rent", "rentals", "repair",
        "report", "republican", "rest", "restaurant", "review", "reviews", "rexroth", "rich", "richardli", "ricoh",
        "ril", "rio", "rip", "ro", "rocks", "rodeo", "rogers", "room", "rs", "rsvp", "ru", "rugby", "ruhr", "run", "rw",
        "rwe", "ryukyu", "sa", "saarland", "safe", "safety", "sakura", "sale", "salon", "samsclub", "samsung", "sandvik",
        "sandvikcoromant", "sanofi", "sap", "sarl", "sas", "save", "saxo", "sb", "sbi", "sbs", "sc", "scb", "schaeffler",
        "schmidt", "scholarships", "school", "schule", "schwarz", "science", "scot", "sd", "se", "search", "seat",
        "secure", "security", "seek", "select", "sener", "services", "seven", "sew", "sex", "sexy", "sfr", "sg", "sh",
        "shangrila", "sharp", "shell", "shia", "shiksha", "shoes", "shop", "shopping", "shouji", "show", "si", "silk",
        "sina", "singles", "site", "sj", "sk", "ski", "skin", "sky", "skype", "sl", "sling", "sm", "smart", "smile",
        "sn", "sncf", "so", "soccer", "social", "softbank", "software", "sohu", "solar", "solutions", "song", "sony",
        "soy", "spa", "space", "sport", "spot", "sr", "srl", "ss", "st", "stada", "staples", "star", "statebank",
        "statefarm", "stc", "stcgroup", "stockholm", "storage", "store", "stream", "studio", "study", "style", "su",
        "sucks", "supplies", "supply", "support", "surf", "surgery", "suzuki", "sv", "swatch", "swiss", "sx", "sy",
        "sydney", "systems", "sz", "tab", "taipei", "talk", "taobao", "target", "tatamotors", "tatar", "tattoo", "tax",
        "taxi", "tc", "tci", "td", "tdk", "team", "tech", "technology", "tel", "temasek", "tennis", "teva", "tf", "tg",
        "th", "thd", "theater", "theatre", "tiaa", "tickets", "tienda", "tips", "tires", "tirol", "tj", "tjmaxx", "tjx",
        "tk", "tkmaxx", "tl", "tm", "tmall", "tn", "to", "today", "tokyo", "ton", "tools", "top", "toray", "toshiba",
        "total", "tours", "town", "toyota", "toys", "tr", "trade", "trading", "training", "travel", "travelers",
        "travelersinsurance", "trust", "trv", "tt", "tube", "tui", "tunes", "tushu", "tv", "tvs", "tw", "tz", "ua",
        "ubank", "ubs", "ug", "uk", "unicom", "university", "uno", "uol", "ups", "us", "uy", "uz", "va", "vacations",
        "vana", "vanguard", "vc", "ve", "vegas", "ventures", "verisign", "vermögensberater", "vermögensberatung",
        "versicherung", "vet", "vg", "vi", "viajes", "video", "vig", "viking", "villas", "vin", "vip", "virgin", "visa",
        "vision", "viva", "vivo", "vlaanderen", "vn", "vodka", "volvo", "vote", "voting", "voto", "voyage", "vu",
        "wales", "walmart", "walter", "wang", "wanggou", "watch", "watches", "weather", "weatherchannel", "webcam",
        "weber", "website", "wed", "wedding", "weibo", "weir", "wf", "whoswho", "wien", "wiki", "williamhill", "win",
        "windows", "wine", "winners", "wme", "wolterskluwer", "woodside", "work", "works", "world", "wow", "ws", "wtc",
        "wtf", "xbox", "xerox", "xihuan", "xin", "ελ", "ευ", "бг", "бел", "дети", "ею", "католик", "ком", "мкд", "мон",
        "москва", "онлайн", "орг", "рус", "рф", "сайт", "срб", "укр", "қаз", "հայ", "ישראל", "קום", "ابوظبي", "ارامكو",
        "الاردن", "البحرين", "الجزائر", "السعودية", "العليان", "المغرب", "امارات", "ایران", "بارت", "بازار", "بيتك",
        "بھارت", "تونس", "سودان", "سورية", "شبكة", "عراق", "عرب", "عمان", "فلسطين", "قطر", "كاثوليك", "كوم", "مصر",
        "مليسيا", "موريتانيا", "موقع", "همراه", "پاکستان", "ڀارت", "कॉम", "नेट", "भारत", "भारतम्", "भारोत", "संगठन",
        "বাংলা", "ভারত", "ভাৰত", "ਭਾਰਤ", "ભારત", "ଭାରତ", "இந்தியா", "இலங்கை", "சிங்கப்பூர்", "భారత్", "ಭಾರತ", "ഭാരതം", "ලංකා",
        "คอม", "ไทย", "ລາວ", "გე", "みんな", "アマゾン", "クラウド", "グーグル", "コム", "ストア", "セール",
        "ファッション", "ポイント", "世界", "中信", "中国", "中國", "中文网", "亚马逊", "企业", "佛山", "信息", "健康",
        "八卦", "公司", "公益", "台湾", "台灣", "商城", "商店", "商标", "嘉里", "嘉里大酒店", "在线", "大拿", "天主教",
        "娱乐", "家電", "广东", "微博", "慈善", "我爱你", "手机", "招聘", "政务", "政府", "新加坡", "新闻", "时尚",
        "書籍", "机构", "淡马锡", "游戏", "澳門", "点看", "移动", "组织机构", "网址", "网店", "网站", "网络", "联通",
        "谷歌", "购物", "通販", "集团", "電訊盈科", "飞利浦", "食品", "餐厅", "香格里拉", "香港", "닷넷", "닷컴", "삼성",
        "한국", "xxx", "xyz", "yachts", "yahoo", "yamaxun", "yandex", "ye", "yodobashi", "yoga", "yokohama", "you",
        "youtube", "yt", "yun", "za", "zappos", "zara", "zero", "zip", "zm", "zone", "zuerich", "zw"
    }.ToFrozenSet(StringComparer.Ordinal);

    public List<IMessageEntity>? Parse(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var result = new List<IMessageEntity>();

        FindMentions(text, result);
        FindHashtags(text, result);
        FindTgUrls(text, result);
        FindUrlsAndEmails(text, result);

        if (result.Count == 0)
        {
            return null;
        }

        result.Sort((a, b) =>
        {
            var offsetCmp = a.Offset.CompareTo(b.Offset);
            return offsetCmp != 0 ? offsetCmp : b.Length.CompareTo(a.Length);
        });

        RemoveIntersectingEntities(result);

        return result.Count > 0 ? result : null;
    }

    private static void RemoveIntersectingEntities(List<IMessageEntity> entities)
    {
        var lastEntityEnd = 0;
        var writeIndex = 0;
        for (var i = 0; i < entities.Count; i++)
        {
            var entity = entities[i];
            if (entity.Length <= 0)
            {
                continue;
            }

            if (entity.Offset >= lastEntityEnd)
            {
                lastEntityEnd = entity.Offset + entity.Length;
                entities[writeIndex++] = entity;
            }
        }

        if (writeIndex < entities.Count)
        {
            entities.RemoveRange(writeIndex, entities.Count - writeIndex);
        }
    }

    private static void FindMentions(string text, List<IMessageEntity> result)
    {
        var index = 0;
        while (index < text.Length)
        {
            var atIndex = text.IndexOf('@', index);
            if (atIndex < 0)
            {
                break;
            }

            if (atIndex > 0)
            {
                var prev = GetPrevRune(text, atIndex, out _);
                if (IsWordCharacter(prev))
                {
                    index = atIndex + 1;
                    continue;
                }
            }

            var mentionBegin = atIndex + 1;
            var ptr = mentionBegin;
            while (ptr < text.Length && IsAlphaDigitOrUnderscore(text[ptr]))
            {
                ptr++;
            }

            var mentionSize = ptr - mentionBegin;
            index = ptr;
            if (mentionSize < 2 || mentionSize > 32)
            {
                continue;
            }

            if (ptr < text.Length)
            {
                var next = GetNextRune(text, ptr, out _);
                if (IsWordCharacter(next))
                {
                    continue;
                }
            }

            if (mentionSize < 4 && !ValidShortUsernames.Contains(text.Substring(mentionBegin, mentionSize)))
            {
                continue;
            }

            result.Add(new TMessageEntityMention
            {
                Offset = atIndex,
                Length = ptr - atIndex
            });
        }
    }

    private static void FindHashtags(string text, List<IMessageEntity> result)
    {
        var index = 0;
        while (index < text.Length)
        {
            var hashIndex = text.IndexOf('#', index);
            if (hashIndex < 0)
            {
                break;
            }

            if (hashIndex > 0)
            {
                var prev = GetPrevRune(text, hashIndex, out _);
                if (IsHashtagLetter(prev, out _))
                {
                    index = hashIndex + 1;
                    continue;
                }
            }

            var ptr = hashIndex + 1;
            var hashtagSize = 0;
            var hashtagEnd = -1;
            var wasLetter = false;

            while (ptr < text.Length)
            {
                var code = GetNextRune(text, ptr, out var nextPtr);
                if (!IsHashtagLetter(code, out var category))
                {
                    break;
                }

                ptr = nextPtr;
                if (hashtagSize == 255)
                {
                    hashtagEnd = ptr;
                }

                if (hashtagSize != 256)
                {
                    wasLetter |= IsLetterCategory(category);
                    hashtagSize++;
                }
            }

            if (hashtagEnd < 0)
            {
                hashtagEnd = ptr;
            }

            index = ptr;
            if (hashtagSize < 1)
            {
                continue;
            }

            if (hashtagEnd == ptr && ptr < text.Length && text[ptr] == '@')
            {
                var usernameEnd = ptr + 1;
                while (usernameEnd < text.Length && usernameEnd - ptr < 33 && IsAlphaDigitOrUnderscore(text[usernameEnd]))
                {
                    usernameEnd++;
                }

                var usernameLength = usernameEnd - ptr - 1;
                if (usernameLength >= 3)
                {
                    ptr = usernameEnd;
                    hashtagEnd = usernameEnd;
                    index = ptr;
                }
            }

            if (ptr < text.Length && text[ptr] == '#')
            {
                continue;
            }

            if (!wasLetter)
            {
                continue;
            }

            result.Add(new TMessageEntityHashtag
            {
                Offset = hashIndex,
                Length = hashtagEnd - hashIndex
            });
        }
    }

    private static void FindTgUrls(string text, List<IMessageEntity> result)
    {
        var index = 0;
        while (text.Length - index > 5)
        {
            var colonIndex = text.IndexOf(':', index);
            if (colonIndex < 0)
            {
                break;
            }

            var urlBegin = -1;
            if (text.Length - colonIndex >= 3 && text[colonIndex + 1] == '/' && text[colonIndex + 2] == '/')
            {
                if (colonIndex >= 2 && IsAsciiEqualIgnoreCase(text, colonIndex - 2, "tg"))
                {
                    urlBegin = colonIndex - 2;
                }
                else if (colonIndex >= 3 && IsAsciiEqualIgnoreCase(text, colonIndex - 3, "ton"))
                {
                    urlBegin = colonIndex - 3;
                }
                else if (colonIndex >= 7 && IsAsciiEqualIgnoreCase(text, colonIndex - 7, "tonsite"))
                {
                    urlBegin = colonIndex - 7;
                }
            }

            if (urlBegin < 0)
            {
                index = colonIndex + 1;
                continue;
            }

            var ptr = colonIndex + 3;
            var domainBegin = ptr;
            while (ptr < text.Length && ptr - domainBegin < 253 && IsAlphaDigitOrUnderscoreOrMinus(text[ptr]))
            {
                ptr++;
            }

            if (ptr == domainBegin)
            {
                index = ptr;
                continue;
            }

            if (ptr < text.Length && (text[ptr] == '/' || text[ptr] == '?' || text[ptr] == '#'))
            {
                var pathEnd = ScanUrlPath(text, ptr + 1);
                while (pathEnd > ptr + 1 && IsBadPathEndChar(text[pathEnd - 1]))
                {
                    pathEnd--;
                }

                if (text[ptr] == '/' || pathEnd > ptr + 1)
                {
                    ptr = pathEnd;
                }
            }

            index = ptr;
            result.Add(new TMessageEntityUrl
            {
                Offset = urlBegin,
                Length = ptr - urlBegin
            });
        }
    }

    private static void FindUrlsAndEmails(string text, List<IMessageEntity> result)
    {
        var startPos = 0;
        while (startPos < text.Length)
        {
            var dotIndex = text.IndexOf('.', startPos);
            if (dotIndex < 0 || dotIndex + 1 == text.Length)
            {
                break;
            }

            if (text[dotIndex + 1] == ' ')
            {
                startPos = dotIndex + 2;
                continue;
            }

            var domainBegin = dotIndex;
            while (domainBegin > startPos)
            {
                var prev = GetPrevRune(text, domainBegin, out var prevIndex);
                if (prevIndex < startPos || !IsDomainSymbol(prev))
                {
                    break;
                }

                domainBegin = prevIndex;
            }

            var lastAtIndex = -1;
            var domainEnd = dotIndex;
            while (domainEnd < text.Length)
            {
                var code = GetNextRune(text, domainEnd, out var nextIndex);
                if (code.Value == '@')
                {
                    lastAtIndex = domainEnd;
                }
                else if (!IsDomainSymbol(code))
                {
                    break;
                }

                domainEnd = nextIndex;
            }

            if (lastAtIndex >= 0)
            {
                while (domainBegin > startPos)
                {
                    var prev = GetPrevRune(text, domainBegin, out var prevIndex);
                    if (prevIndex < startPos || !IsUserDataSymbol(prev))
                    {
                        break;
                    }

                    domainBegin = prevIndex;
                }
            }

            var urlEnd = domainEnd;
            if (urlEnd < text.Length && text[urlEnd] == ':')
            {
                var portEnd = urlEnd + 1;
                while (portEnd < text.Length && IsAsciiDigit(text[portEnd]))
                {
                    portEnd++;
                }

                var portBegin = urlEnd + 1;
                while (portBegin < portEnd && text[portBegin] == '0')
                {
                    portBegin++;
                }

                if (portBegin != portEnd && portEnd - portBegin <= 5 &&
                    uint.TryParse(text.AsSpan(portBegin, portEnd - portBegin), out var port) && port <= 65535)
                {
                    urlEnd = portEnd;
                }
            }

            if (urlEnd < text.Length && (text[urlEnd] == '/' || text[urlEnd] == '?' || text[urlEnd] == '#'))
            {
                var pathEnd = ScanUrlPath(text, urlEnd + 1);
                while (pathEnd > urlEnd + 1 && IsBadPathEndChar(text[pathEnd - 1]))
                {
                    pathEnd--;
                }

                if (text[urlEnd] == '/' || pathEnd > urlEnd + 1)
                {
                    urlEnd = pathEnd;
                }
            }

            while (urlEnd > dotIndex + 1 && text[urlEnd - 1] == '.')
            {
                urlEnd--;
            }

            var isBad = false;
            var urlBegin = domainBegin;
            if (urlBegin > startPos && text[urlBegin - 1] == '@')
            {
                if (lastAtIndex >= 0)
                {
                    isBad = true;
                }

                var userDataBegin = urlBegin - 1;
                while (userDataBegin > startPos)
                {
                    var prev = GetPrevRune(text, userDataBegin, out var prevIndex);
                    if (prevIndex < startPos || !IsUserDataSymbol(prev))
                    {
                        break;
                    }

                    userDataBegin = prevIndex;
                }

                if (userDataBegin == urlBegin - 1)
                {
                    isBad = true;
                }

                urlBegin = userDataBegin;
            }

            if (urlBegin > startPos)
            {
                if (urlBegin - startPos >= 6 &&
                    text[urlBegin - 3] == ':' && text[urlBegin - 2] == '/' && text[urlBegin - 1] == '/')
                {
                    var protocolBegin = urlBegin - 3;
                    while (protocolBegin > startPos)
                    {
                        var prev = GetPrevRune(text, protocolBegin, out var prevIndex);
                        if (prevIndex < startPos || !IsProtocolSymbol(prev))
                        {
                            break;
                        }

                        protocolBegin = prevIndex;
                    }

                    var protocolSpan = text.AsSpan(protocolBegin, urlBegin - 3 - protocolBegin);
                    if (protocolSpan.EndsWith("http", StringComparison.OrdinalIgnoreCase) &&
                        !protocolSpan.Equals("shttp", StringComparison.OrdinalIgnoreCase))
                    {
                        urlBegin -= 7;
                    }
                    else if (protocolSpan.EndsWith("https", StringComparison.OrdinalIgnoreCase))
                    {
                        urlBegin -= 8;
                    }
                    else if (protocolSpan.EndsWith("ftp", StringComparison.OrdinalIgnoreCase) &&
                             !protocolSpan.Equals("tftp", StringComparison.OrdinalIgnoreCase) &&
                             !protocolSpan.Equals("sftp", StringComparison.OrdinalIgnoreCase))
                    {
                        urlBegin -= 6;
                    }
                    else if (protocolSpan.EndsWith("tonsite", StringComparison.OrdinalIgnoreCase))
                    {
                        urlBegin -= 10;
                    }
                    else
                    {
                        isBad = true;
                    }
                }
                else
                {
                    var prefixBack = GetPrevRune(text, urlBegin, out _);
                    if (IsWordCharacter(prefixBack) || prefixBack.Value == '/' || prefixBack.Value == '#' ||
                        prefixBack.Value == '@')
                    {
                        isBad = true;
                    }
                }
            }

            if (!isBad && urlEnd > dotIndex + 1)
            {
                var candidate = text.AsSpan(urlBegin, urlEnd - urlBegin);
                if (IsEmailAddress(candidate))
                {
                    result.Add(new TMessageEntityEmail
                    {
                        Offset = urlBegin,
                        Length = urlEnd - urlBegin
                    });
                }
                else if (candidate.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) &&
                         IsEmailAddress(candidate[7..]))
                {
                    result.Add(new TMessageEntityEmail
                    {
                        Offset = urlBegin + 7,
                        Length = urlEnd - urlBegin - 7
                    });
                }
                else
                {
                    var fixedEnd = FixUrl(text, urlBegin, urlEnd);
                    if (fixedEnd > urlBegin)
                    {
                        result.Add(new TMessageEntityUrl
                        {
                            Offset = urlBegin,
                            Length = fixedEnd - urlBegin
                        });
                    }
                }

                while (urlEnd < text.Length && text[urlEnd] == '.')
                {
                    urlEnd++;
                }
            }
            else
            {
                while (urlEnd > dotIndex + 1 && text[urlEnd - 1] != '.')
                {
                    urlEnd--;
                }
            }

            if (urlEnd <= dotIndex)
            {
                urlEnd = dotIndex + 1;
            }

            startPos = urlEnd;
        }
    }

    private static int FixUrl(string text, int urlBegin, int urlEnd)
    {
        var span = text.AsSpan(urlBegin, urlEnd - urlBegin);
        var hasProtocol = false;
        var domainOffset = 0;

        if (span.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            span.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            span.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase) ||
            span.StartsWith("tonsite://", StringComparison.OrdinalIgnoreCase))
        {
            var colonPos = span.IndexOf(':');
            domainOffset = colonPos + 3;
            hasProtocol = true;
        }

        var afterProtocol = span[domainOffset..];
        var domainLen = afterProtocol.IndexOfAny('/', '?', '#');
        if (domainLen < 0)
        {
            domainLen = afterProtocol.Length;
        }

        var domain = afterProtocol[..domainLen];
        var path = afterProtocol[domainLen..];

        var atPos = domain.IndexOf('@');
        if (atPos >= 0)
        {
            domain = domain[(atPos + 1)..];
        }

        var portColonPos = domain.LastIndexOf(':');
        if (portColonPos >= 0)
        {
            domain = domain[..portColonPos];
        }

        if (domain.Equals("teiegram.org", StringComparison.OrdinalIgnoreCase))
        {
            return -1;
        }

        var balanceParen = 0;
        var balanceBracket = 0;
        var balanceBrace = 0;
        var pathPos = 0;
        for (; pathPos < path.Length; pathPos++)
        {
            switch (path[pathPos])
            {
                case '(':
                    balanceParen++;
                    break;
                case '[':
                    balanceBracket++;
                    break;
                case '{':
                    balanceBrace++;
                    break;
                case ')':
                    balanceParen--;
                    break;
                case ']':
                    balanceBracket--;
                    break;
                case '}':
                    balanceBrace--;
                    break;
            }

            if (balanceParen < 0 || balanceBracket < 0 || balanceBrace < 0)
            {
                break;
            }
        }

        while (pathPos > 0 && IsBadPathEndChar(path[pathPos - 1]))
        {
            pathPos--;
        }

        var fixedEnd = urlEnd - (path.Length - pathPos);

        var prev = 0;
        var lastLabelStart = 0;
        var domainPartCount = 0;
        var hasNonDigit = false;
        var isIpv4 = true;

        for (var i = 0; i <= domain.Length; i++)
        {
            if (i == domain.Length || domain[i] == '.')
            {
                var partSize = i - prev;
                if (partSize == 0 || partSize >= 64 || domain[i - 1] == '-')
                {
                    return -1;
                }

                if (isIpv4)
                {
                    if (partSize > 3)
                    {
                        isIpv4 = false;
                    }
                    else if (partSize == 3 &&
                             (domain[prev] >= '3' ||
                              (domain[prev] == '2' &&
                               (domain[prev + 1] >= '6' || (domain[prev + 1] == '5' && domain[prev + 2] >= '6')))))
                    {
                        isIpv4 = false;
                    }

                    if (domain[prev] == '0' && partSize >= 2)
                    {
                        isIpv4 = false;
                    }
                }

                domainPartCount++;
                lastLabelStart = prev;
                if (i != domain.Length)
                {
                    prev = i + 1;
                }
            }
            else if (!IsAsciiDigit(domain[i]))
            {
                isIpv4 = false;
                hasNonDigit = true;
            }
        }

        if (domainPartCount == 1)
        {
            return -1;
        }

        if (isIpv4 && domainPartCount == 4)
        {
            return fixedEnd;
        }

        if (!hasNonDigit)
        {
            return -1;
        }

        var tld = domain[lastLabelStart..];
        if (CountRunes(tld) <= 1)
        {
            return -1;
        }

        if (tld.StartsWith("xn--", StringComparison.Ordinal))
        {
            if (tld.Length <= 5)
            {
                return -1;
            }

            foreach (var c in tld[4..])
            {
                if (!IsAlphaDigit(c))
                {
                    return -1;
                }
            }
        }
        else
        {
            if (tld.IndexOf('_') >= 0 || tld.IndexOf('-') >= 0)
            {
                return -1;
            }

            if (!hasProtocol && !IsCommonTld(tld))
            {
                return -1;
            }
        }

        for (var idx = lastLabelStart - 2; idx >= 0; idx--)
        {
            if (domain[idx] == '_')
            {
                return -1;
            }

            if (domain[idx] == '.')
            {
                break;
            }
        }

        return fixedEnd;
    }

    private static bool IsCommonTld(ReadOnlySpan<char> tld)
    {
        var isLower = true;
        foreach (var c in tld)
        {
            if (c is < 'a' or > 'z')
            {
                isLower = false;
                break;
            }
        }

        if (isLower)
        {
            return CommonTlds.Contains(tld.ToString());
        }

        var lower = tld.ToString().ToLowerInvariant();
        if (lower.Length > 1 && tld.Length > 1 &&
            !tld.SequenceEqual(lower.AsSpan()) &&
            tld[1..].SequenceEqual(lower.AsSpan()[1..]))
        {
            // Reject Title-cased TLDs like "Com" while allowing ALL-CAPS "COM" or lowercase "com"
            return false;
        }

        return CommonTlds.Contains(lower);
    }

    private static bool IsEmailAddress(ReadOnlySpan<char> str)
    {
        var atPos = str.IndexOf('@');
        if (atPos <= 0 || atPos == str.Length - 1)
        {
            return false;
        }

        var userdata = str[..atPos];
        var domain = str[(atPos + 1)..];
        if (domain.IndexOf('@') >= 0)
        {
            return false;
        }

        var prev = 0;
        var userdataPartCount = 0;
        for (var i = 0; i < userdata.Length; i++)
        {
            if (userdata[i] == '.' || userdata[i] == '+')
            {
                if (i - prev >= 27)
                {
                    return false;
                }

                userdataPartCount++;
                prev = i + 1;
            }
            else if (!IsAlphaDigitOrUnderscoreOrMinus(userdata[i]))
            {
                return false;
            }
        }

        userdataPartCount++;
        if (userdataPartCount >= 12)
        {
            return false;
        }

        var lastPartLength = userdata.Length - prev;
        if (lastPartLength == 0 || lastPartLength >= 36)
        {
            return false;
        }

        var domainParts = new List<Range>();
        var partStart = 0;
        for (var i = 0; i <= domain.Length; i++)
        {
            if (i == domain.Length || domain[i] == '.')
            {
                domainParts.Add(partStart..i);
                partStart = i + 1;
            }
        }

        if (domainParts.Count <= 1 || domainParts.Count > 7)
        {
            return false;
        }

        var tld = domain[domainParts[^1]];
        if (tld.Length <= 1 || tld.Length >= 9)
        {
            return false;
        }

        foreach (var c in tld)
        {
            if (!IsAsciiAlpha(c))
            {
                return false;
            }
        }

        for (var p = 0; p < domainParts.Count - 1; p++)
        {
            var part = domain[domainParts[p]];
            if (part.IsEmpty || part.Length >= 31)
            {
                return false;
            }

            foreach (var c in part)
            {
                if (!IsAlphaDigitOrUnderscoreOrMinus(c))
                {
                    return false;
                }
            }

            if (!IsAlphaDigit(part[0]) || !IsAlphaDigit(part[^1]))
            {
                return false;
            }
        }

        return true;
    }

    private static int ScanUrlPath(string text, int start)
    {
        var ptr = start;
        while (ptr < text.Length)
        {
            var code = GetNextRune(text, ptr, out var nextPtr);
            if (!IsUrlPathSymbol(code))
            {
                break;
            }

            ptr = nextPtr;
        }

        return ptr;
    }

    private static bool IsUrlUnicodeSymbol(Rune c)
    {
        if (0x2000 <= c.Value && c.Value <= 0x206f)
        {
            return c.Value == 0x200c || c.Value == 0x200d || (0x2010 <= c.Value && c.Value <= 0x2015);
        }

        var category = Rune.GetUnicodeCategory(c);
        return category is not (UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
               && !Rune.IsWhiteSpace(c);
    }

    private static bool IsUrlPathSymbol(Rune c)
    {
        return c.Value switch
        {
            '\n' or '<' or '>' or '"' or 0x00ab or 0x00bb => false,
            _ => IsUrlUnicodeSymbol(c)
        };
    }

    private static bool IsProtocolSymbol(Rune c)
    {
        if (c.Value < 0x80)
        {
            return IsAlphaDigit((char)c.Value) || c.Value == '+' || c.Value == '-';
        }

        return IsUrlUnicodeSymbol(c);
    }

    private static bool IsUserDataSymbol(Rune c)
    {
        return c.Value switch
        {
            '\n' or '/' or '[' or ']' or '{' or '}' or '(' or ')' or '\'' or '`' or '<' or '>' or '"' or '@' or 0x00ab or 0x00bb => false,
            _ => IsUrlUnicodeSymbol(c)
        };
    }

    private static bool IsDomainSymbol(Rune c)
    {
        if (c.Value < 0xc0)
        {
            var ch = (char)c.Value;
            return ch == '.' || IsAlphaDigitOrUnderscoreOrMinus(ch) || ch == '~';
        }

        return IsUrlUnicodeSymbol(c);
    }

    private static bool IsHashtagLetter(Rune c, out UnicodeCategory category)
    {
        category = Rune.GetUnicodeCategory(c);
        if (c.Value == '_' || c.Value == 0x200c || c.Value == 0x00b7 || (0x0d80 <= c.Value && c.Value <= 0x0dff))
        {
            return true;
        }

        return category is UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter
            or UnicodeCategory.OtherLetter;
    }

    private static bool IsLetterCategory(UnicodeCategory category)
    {
        return category is UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter
            or UnicodeCategory.OtherLetter;
    }

    private static bool IsWordCharacter(Rune c)
    {
        if (c.Value == '_')
        {
            return true;
        }

        var category = Rune.GetUnicodeCategory(c);
        return category is UnicodeCategory.UppercaseLetter
            or UnicodeCategory.LowercaseLetter
            or UnicodeCategory.TitlecaseLetter
            or UnicodeCategory.ModifierLetter
            or UnicodeCategory.OtherLetter
            or UnicodeCategory.DecimalDigitNumber
            or UnicodeCategory.LetterNumber
            or UnicodeCategory.OtherNumber;
    }

    private static bool IsAsciiDigit(char c) => c is >= '0' and <= '9';

    private static bool IsAsciiAlpha(char c) => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');

    private static bool IsAlphaDigit(char c) => IsAsciiDigit(c) || IsAsciiAlpha(c);

    private static bool IsAlphaDigitOrUnderscore(char c) => IsAlphaDigit(c) || c == '_';

    private static bool IsAlphaDigitOrUnderscoreOrMinus(char c) => IsAlphaDigitOrUnderscore(c) || c == '-';

    private static bool IsBadPathEndChar(char c) => Array.IndexOf(BadPathEndChars, c) >= 0;

    private static bool IsAsciiEqualIgnoreCase(string text, int offset, string target)
    {
        return text.AsSpan(offset, target.Length).Equals(target.AsSpan(), StringComparison.OrdinalIgnoreCase);
    }

    private static Rune GetNextRune(string text, int index, out int nextIndex)
    {
        if (Rune.DecodeFromUtf16(text.AsSpan(index), out var rune, out var charsConsumed) == System.Buffers.OperationStatus.Done)
        {
            nextIndex = index + charsConsumed;
            return rune;
        }

        nextIndex = index + 1;
        return Rune.ReplacementChar;
    }

    private static Rune GetPrevRune(string text, int index, out int prevIndex)
    {
        if (Rune.DecodeLastFromUtf16(text.AsSpan(0, index), out var rune, out var charsConsumed) == System.Buffers.OperationStatus.Done)
        {
            prevIndex = index - charsConsumed;
            return rune;
        }

        prevIndex = index - 1;
        return Rune.ReplacementChar;
    }

    private static int CountRunes(ReadOnlySpan<char> span)
    {
        var count = 0;
        var i = 0;
        while (i < span.Length)
        {
            if (Rune.DecodeFromUtf16(span[i..], out _, out var consumed) == System.Buffers.OperationStatus.Done)
            {
                i += consumed;
            }
            else
            {
                i++;
            }

            count++;
        }

        return count;
    }
}
