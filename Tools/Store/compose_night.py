# The two Night Forest store pictures (DRAFT). usage: python3 compose_night.py <project_dir> <frames_dir> <out_dir>
import os, sys
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "compose_store.py")).read().split("caps = json.load")[0]
sys.argv = [sys.argv[0], sys.argv[1], "-", sys.argv[3]] + [sys.argv[2]]; exec(compile(src, "c", "exec")); fr = sys.argv[4]
CAPS = {"en-US": ["SURVIVE\nTHE *NIGHT*", "THROW THEM\nIN THE *FIRE*"], "es-419": ["SOBREVIVE\nA LA *NOCHE*", "¡LÁNZALOS\nAL *FUEGO!*"], "fr-FR": ["SURVIS\nÀ LA *NUIT*", "JETTE-LES\nAU *FEU !*"], "pt-BR": ["SOBREVIVA\nÀ *NOITE*", "JOGUE ELES\nNO *FOGO!*"],
        "id": ["BERTAHAN\n*SEMALAM*", "LEMPAR\nKE *API!*"], "th": ["เอาตัวรอด\n*ให้พ้นคืน*", "ขว้าง\n*ลงกองไฟ!*"], "vi": ["SỐNG SÓT\n*QUA ĐÊM*", "NÉM VÀO\n*LỬA!*"]}
for lang, t in CAPS.items():
    for kind, size in SIZES.items():
        d = os.path.join(out, lang, kind); os.makedirs(d, exist_ok=True)
        for n, (f, box) in enumerate((("store_a_30", (0.0, 0.066, 0.93)), ("store_c_06", (0.03, 0.03, 0.97)))):
            im = grade(Image.open(os.path.join(fr, f + ".jpg")).convert("RGB")); W, H = im.size; x, y, k = box; im = im.crop((int(x * W), int(y * H), int((x + k) * W), int((y + k) * H))).resize((W, H), Image.LANCZOS)
            caption(fit(im, size), t[n], lang).save(os.path.join(d, f"night_{n + 1}.jpg"), quality=92)
