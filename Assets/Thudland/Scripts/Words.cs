// Thudland — the words of the Night Forest mode in the game's seven store languages (the phone's language decides; English otherwise).
// Thai needs its own font. The rest of the game is still English only.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public static class Words
    {
        public static readonly string[] Codes = { "en", "es", "fr", "id", "pt", "th", "vi" };
        static int lang = -1;
        public static int Lang
        {
            get
            {
                if (lang < 0) lang = Application.systemLanguage switch { SystemLanguage.Spanish => 1, SystemLanguage.French => 2, SystemLanguage.Indonesian => 3, SystemLanguage.Portuguese => 4, SystemLanguage.Thai => 5, SystemLanguage.Vietnamese => 6, _ => 0 };
                return lang;
            }
            set => lang = value;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Clean() => lang = -1;

        static Font kanit; static Font Kanit => kanit ? kanit : (kanit = Resources.Load<Font>("Fonts/Kanit-Black"));
        public static Font Display => Lang == 5 ? Kanit : UiKit.Display;
        public static Font Ui => Lang == 5 ? Kanit : UiKit.UiBlack;

        public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            ["title"] = new[] { "NIGHT FOREST", "BOSQUE NOCTURNO", "FORÊT DE NUIT", "HUTAN MALAM", "FLORESTA NOTURNA", "ป่ายามค่ำคืน", "RỪNG ĐÊM" },
            ["short"] = new[] { "FOREST", "BOSQUE", "FORÊT", "HUTAN", "FLORESTA", "ป่า", "RỪNG" },
            ["night"] = new[] { "NIGHT {0}", "NOCHE {0}", "NUIT {0}", "MALAM {0}", "NOITE {0}", "คืนที่ {0}", "ĐÊM {0}" },
            ["h_log"] = new[] { "Drag a log onto the fire", "Arrastra un tronco al fuego", "Mets une bûche dans le feu", "Seret kayu ke api", "Arraste uma tora até o fogo", "ลากท่อนไม้ไปที่กองไฟ", "Kéo khúc gỗ vào lửa" },
            ["h_throw"] = new[] { "Grab it and throw it!", "¡Agárralo y lánzalo!", "Attrape-le et lance-le !", "Pegang dan lempar!", "Pegue e arremesse!", "จับแล้วขว้างเลย!", "Tóm lấy và ném đi!" },
            ["h_light"] = new[] { "Keep Thud in the light", "Mantén a Thud en la luz", "Garde Thud dans la lumière", "Jaga Thud tetap di cahaya", "Mantenha o Thud na luz", "ให้ Thud อยู่ในแสงไฟ", "Giữ Thud trong ánh sáng" },
            ["fire_low"] = new[] { "The fire is low!", "¡El fuego se apaga!", "Le feu faiblit !", "Api mengecil!", "O fogo está fraco!", "ไฟใกล้มอดแล้ว!", "Lửa sắp tắt!" },
            ["fire_out"] = new[] { "The fire is out!", "¡Se apagó el fuego!", "Le feu est éteint !", "Apinya padam!", "O fogo apagou!", "ไฟดับแล้ว!", "Lửa tắt rồi!" },
            ["won"] = new[] { "YOU MADE IT!", "¡LO LOGRASTE!", "BIEN JOUÉ !", "BERHASIL!", "CONSEGUIU!", "รอดแล้ว!", "SỐNG SÓT!" },
            ["won_line"] = new[] { "Night {0} survived", "Noche {0} superada", "Nuit {0} réussie", "Malam {0} selesai", "Noite {0} vencida", "ผ่านคืนที่ {0} แล้ว", "Đã qua đêm {0}" },
            ["lost"] = new[] { "TOO MANY BONKS!", "¡DEMASIADOS GOLPES!", "TROP DE COUPS !", "KEBANYAKAN PUKULAN!", "PANCADAS DEMAIS!", "โดนทุบเยอะไป!", "BỊ ĐẬP QUÁ NHIỀU!" },
            ["lost_line"] = new[] { "Thud needs a nap.", "Thud necesita una siesta.", "Thud a besoin d'une sieste.", "Thud butuh tidur siang.", "Thud precisa de um cochilo.", "Thud ขอนอนพักหน่อย", "Thud cần ngủ một giấc." },
            ["go_on"] = new[] { "KEEP GOING", "SEGUIR", "CONTINUER", "LANJUTKAN", "CONTINUAR", "เล่นต่อ", "CHƠI TIẾP" },
            ["double"] = new[] { "STARS x2", "ESTRELLAS x2", "ÉTOILES x2", "BINTANG x2", "ESTRELAS x2", "ดาว x2", "SAO x2" },
            ["next"] = new[] { "NEXT NIGHT", "OTRA NOCHE", "NUIT SUIVANTE", "MALAM LAGI", "PRÓXIMA NOITE", "คืนต่อไป", "ĐÊM TIẾP" },
            ["again"] = new[] { "TRY AGAIN", "OTRA VEZ", "RÉESSAYER", "COBA LAGI", "DE NOVO", "ลองใหม่", "THỬ LẠI" },
            ["free"] = new[] { "FREE PLAY", "JUEGO LIBRE", "JEU LIBRE", "MAIN BEBAS", "JOGO LIVRE", "เล่นอิสระ", "CHƠI TỰ DO" },
            ["start"] = new[] { "START", "EMPEZAR", "JOUER", "MULAI", "COMEÇAR", "เริ่ม", "BẮT ĐẦU" },
            ["bigger"] = new[] { "BIGGER FIRE", "MÁS FUEGO", "PLUS DE FEU", "API LEBIH BESAR", "FOGO MAIOR", "กองไฟใหญ่ขึ้น", "LỬA TO HƠN" },
            ["best"] = new[] { "Best: night {0}", "Récord: noche {0}", "Record : nuit {0}", "Rekor: malam {0}", "Recorde: noite {0}", "สถิติ: คืนที่ {0}", "Kỷ lục: đêm {0}" },
            ["until6"] = new[] { "Not until 6 AM!", "¡No hasta las 6!", "Pas avant 6 h !", "Tunggu jam 6 pagi!", "Só às 6 da manhã!", "รอถึง 6 โมงเช้า!", "Chờ đến 6 giờ sáng!" },
            ["stopped"] = new[] { "Night stopped", "Noche detenida", "Nuit arrêtée", "Malam dihentikan", "Noite encerrada", "หยุดแล้ว", "Đã dừng" },
        };

        public static string T(string key) => Table.TryGetValue(key, out var w) ? w[Lang] : key;
        public static string T(string key, int n) => T(key).Replace("{0}", n.ToString());

        /// <summary>Puts a word on a button in the right font and lets it shrink to fit.</summary>
        public static Button Fit(Button b, int min = 22)
        {
            var t = b.GetComponentInChildren<Text>(); if (t.font == UiKit.Display) t.font = Display; else t.font = Ui; if (Lang == 5) t.fontSize = Mathf.RoundToInt(t.fontSize * 1.25f);      // the Thai letters are drawn smaller
            var icon = b.transform.Find("Face/Icon") as RectTransform;
            if (icon != null && icon.anchorMin.x == 0.5f) { float w = Mathf.Min(t.preferredWidth, ((RectTransform)b.transform).sizeDelta.x - icon.sizeDelta.x - 60f); icon.anchoredPosition = new Vector2(-w * 0.5f - 6f, icon.anchoredPosition.y); }      // the picture was placed for the other font
            Shrink(t, min); return b;
        }
        public static Text Shrink(Text t, int min = 22) { t.resizeTextForBestFit = true; t.resizeTextMinSize = min; t.resizeTextMaxSize = t.fontSize; t.verticalOverflow = VerticalWrapMode.Truncate; return t; }
    }
}
