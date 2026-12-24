import json,sys
p=sys.argv[1]; c=json.load(open(p))
eight={"en-US":"*18* LOOKS\nTO UNLOCK","es-419":"*18* LOOKS\nPARA THUD","pt-BR":"*18* VISUAIS\nPRO THUD","fr-FR":"*18* LOOKS\nPOUR THUD","id":"*18* GAYA\nBUAT THUD","th":"*18* ลุค\nให้ปลดล็อก","vi":"*18* BỘ ĐỒ\nCHO THUD"}
for k,v in eight.items(): c[k][7]=v
S = {
 "en-US": {3: "BULL, GOAT\n& *OSTRICH!*", 4: "*12* SILLY\nTOY WEAPONS", 5: "KART, TRUCK\n& *ROCKET!*", 8: "WIN *STARS*,\nUNLOCK LOOKS"},
 "es-419": {3: "TORO, CABRA\nY *AVESTRUZ*", 5: "KART, CAMIÓN\nY *COHETE*", 8: "GANA *ESTRELLAS*\nY LOOKS"},
 "pt-BR": {3: "TOURO, CABRA\nE *AVESTRUZ*", 5: "KART, CAMINHÃO\nE *FOGUETE*", 8: "GANHE *ESTRELAS*\nE VISUAIS"},
 "fr-FR": {1: "ATTRAPE\nET *LANCE !*", 2: "*4* FOLLES\nCATASTROPHES", 3: "TAUREAU, CHÈVRE\nET *AUTRUCHE*", 4: "*12* ARMES\nJOUETS", 5: "KART, CAMION\nET *FUSÉE*", 7: "CONSTRUIS\nET *DÉTRUIS !*", 8: "DES *ÉTOILES*\nET DES LOOKS !"},
 "id": {3: "BANTENG, KAMBING\n& *BURUNG UNTA*", 4: "*12* SENJATA\nMAINAN", 5: "GOKART, TRUK\n& *ROKET*", 6: "*4* PETA,\nSIANG-MALAM", 7: "BANGUN LALU\n*HANCURKAN!*", 8: "RAIH *BINTANG*\nDAN GAYA"},
 "th": {3: "วัวกระทิง แพะ\nและ*นกกระจอกเทศ*", 5: "คาร์ต รถยักษ์\nและ*จรวด*", 8: "เก็บ*ดาว*\nปลดล็อกลุค"},
 "vi": {3: "BÒ ĐỰC, DÊ\nVÀ *ĐÀ ĐIỂU*", 5: "KART, XE TẢI\nVÀ *TÊN LỬA*", 8: "GIÀNH *SAO*,\nMỞ ĐỒ MỚI"},
}
for k, d in S.items():
    for n, t in d.items(): c[k][n - 1] = t
json.dump({k:c[k] for k in eight},open(sys.argv[2],'w'),ensure_ascii=False,indent=1)
