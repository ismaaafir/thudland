import json,sys
p=sys.argv[1]; c=json.load(open(p))
eight={"en-US":"*18* LOOKS\nTO UNLOCK","es-419":"*18* LOOKS\nPARA THUD","pt-BR":"*18* VISUAIS\nPRO THUD","fr-FR":"*18* LOOKS\nPOUR THUD","id":"*18* GAYA\nBUAT THUD","th":"*18* ลุค\nให้ปลดล็อก","vi":"*18* BỘ ĐỒ\nCHO THUD"}
for k,v in eight.items(): c[k][7]=v
en = c["en-US"]; en[2] = "UNLEASH *3*\nANIMALS"; en[3] = "*12* TOY\nWEAPONS"; en[4] = "CRASH *3*\nVEHICLES"
fr = c["fr-FR"]; fr[0] = "ATTRAPE\nET *LANCE !*"; fr[1] = "*4* FOLLES\nCATASTROPHES"; fr[2] = "LÂCHE *3*\nANIMAUX"; fr[3] = "*12* ARMES\nJOUETS"; fr[4] = "CRASHE *3*\nVÉHICULES"; fr[6] = "CONSTRUIS\nET *DÉTRUIS !*"
es = c["es-419"]; es[2] = "SUELTA *3*\nANIMALES"; es[4] = "CHOCA *3*\nVEHÍCULOS"
pt = c["pt-BR"]; pt[2] = "SOLTE *3*\nANIMAIS"; pt[4] = "BATA *3*\nVEÍCULOS"
d = c["id"]; d[2] = "LEPASKAN *3*\nHEWAN"; d[3] = "*12* SENJATA\nMAINAN"; d[4] = "TABRAKKAN\n*3* KENDARAAN"; d[5] = "*4* PETA,\nSIANG-MALAM"; d[6] = "BANGUN LALU\n*HANCURKAN!*"
v = c["vi"]; v[2] = "THẢ *3*\nCON VẬT"; v[4] = "ĐÂM NÁT\n*3* LOẠI XE"
t = c["th"]; t[2] = "ปล่อยสัตว์\n*3* ตัว"; t[4] = "ชนให้กระจาย\n*3* คัน"
json.dump({k:c[k] for k in eight},open(sys.argv[2],'w'),ensure_ascii=False,indent=1)
