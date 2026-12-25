import json, os, sys
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
T = "Thudland: Ragdoll Sandbox 3D"
L = {}
L["en-US"] = ("Offline ragdoll physics playground: grab, swing & throw Thud into 4 disasters", """Thudland is a 3D ragdoll sandbox playground: grab Thud, swing him round and let go. Floppy physics, four wild disasters, animals, vehicles and four maps, all offline.

GRAB. SWING. THROW.
Put one finger on Thud and drag. He flops, swings and spins with real ragdoll physics, then flies across the map the moment you let go. He dusts himself off, gets back on his feet and looks right at you, ready for the next throw.

Thudland is a ragdoll physics game made for experiments, a ragdoll playground for your pocket. The tray holds 34 things and up to 60 fit on one map: mix weapons, animals, vehicles and disasters and see what happens to Thud.

FOUR WILD DISASTERS
• A tornado that sucks up everything in reach
• A tsunami that sweeps across the play area
• Meteor rain: flaming rocks that smash everything they hit
• A black hole that pulls in everything nearby

12 TOY WEAPONS
Spring Glove, Squeaky Hammer, Chicken Flail, Party Bomb, Confetti Cannon, Pillow Mace, Plunger Launcher, Magnet Glove and more. Every one hits, sticks, pulls or launches in its own way.

ANIMALS AND VEHICLES
• A bull that charges, a goat that headbutts and an ostrich that runs in circles first
• Strap Thud into a go-kart, a monster truck or a rocket cart and crash it

FOUR MAPS, DAY OR NIGHT
Toy Park, Farm, Beach Town and Snow Town. Every map has its own scenery to crash into: a swing and a slide, a barn and a tractor, beach huts, snowmen. Watch the sun go down, play under the moon, and switch on rain or snow whenever you like.

BUILD A SCENE, THEN BREAK IT
12 props to play with: line up dominoes, stack crates and hay bales, add a ramp, a trampoline and a target. Save up to three scenes, load one later and wreck it again. Tap reset and Thud is back on his feet; tap clear and the map is empty for the next idea.

5 ROTATING GOALS
Fling Thud sky-high, hit the target, topple the dominoes, knock down the tower, launch him as far as you can. Beat the clock to win stars.

DRESS UP THUD
18 looks with party hats, crowns, cowboy hats, viking helmets and more. 6 are free from the start. Win goal stars to unlock the rest, or choose to watch an ad.

FAIR AND SIMPLE
• Plays fully offline, no connection needed
• One-thumb controls
• No banner ads and no forced ads while you play on a map. An ad may show when you change map
• 18 things and the Toy Park map are open from the start. The rest unlock as you play, or sooner if you choose to watch an ad

HOW TO PLAY
1. Press on Thud, or on anything else, and drag to swing it
2. Let go to throw. The faster your finger moves, the further he flies
3. Pick a toy, an animal, a vehicle or a disaster from the tray, then tap it to set it off

WHAT MAKES IT DIFFERENT
• A 3D ragdoll who stands on his own two feet, gets knocked over and gets up again
• Goofy toy-box action: no blood, just bumps, squeaks and confetti
• One ragdoll sandbox where everything reacts to everything else

Thud is a soft vinyl toy with ball joints and a big face, built to be thrown around his own playground.

If you like ragdoll games, physics simulators and offline games for short breaks, Thudland is made for you. Throw first, ask questions later.""")
L["es-419"] = ("Parque ragdoll sin conexión: agarra, gira y lanza a Thud a 4 desastres", """Thudland es un ragdoll sandbox en 3D: agarra a Thud, hazlo girar y suéltalo. Física blandita, cuatro desastres locos, animales, vehículos y cuatro mapas, todo sin conexión.

AGARRA. GIRA. LANZA.
Pon un dedo sobre Thud y arrastra. Se tambalea, se balancea y da vueltas con física ragdoll de verdad, y vuela por el mapa en cuanto lo sueltas. Después se levanta solo y te mira, listo para el siguiente lanzamiento.

Thudland es un juego de física ragdoll hecho para experimentar, un parque ragdoll de bolsillo. Hay 34 cosas en la bandeja y caben hasta 60 en un mapa: mezcla armas, animales, vehículos y desastres en un mismo mapa y mira qué le pasa a Thud.

CUATRO DESASTRES LOCOS
• Un tornado que se traga todo lo que tiene cerca
• Un tsunami que barre la zona de juego
• Lluvia de meteoritos: rocas en llamas que rompen todo lo que tocan
• Un agujero negro que atrae todo lo que está cerca

12 ARMAS DE JUGUETE
Guante con resorte, martillo chillón, mangual de pollo, bomba de fiesta, cañón de confeti, maza de almohada, lanzador de destapacaños, guante magnético y más. Cada una golpea, pega, atrae o lanza a su manera.

ANIMALES Y VEHÍCULOS
• Un toro que embiste, una cabra que da topetazos y un avestruz que primero corre en círculos
• Sube a Thud a un kart, un monster truck o un carrito cohete y estréllalo

CUATRO MAPAS, DE DÍA O DE NOCHE
Parque de juguetes, granja, pueblo playero y pueblo nevado. Cada mapa tiene su propio escenario para estrellarse: columpios y un tobogán, un granero y un tractor, casetas de playa, muñecos de nieve. Mira cómo cae el sol, juega bajo la luna y activa la lluvia o la nieve cuando quieras.

ARMA UNA ESCENA Y DESTRÚYELA
12 objetos para jugar: alinea fichas de dominó, apila cajas y pacas de heno, agrega una rampa, un trampolín y un blanco. Guarda hasta tres escenas, carga una más tarde y destrózala otra vez. Toca reiniciar y Thud vuelve a estar de pie; toca limpiar y el mapa queda vacío para la próxima idea.

5 DESAFÍOS QUE SE TURNAN
Lanza a Thud a lo más alto, dale al blanco, tira el dominó, derriba la torre y mándalo lo más lejos que puedas. Gánale al reloj para conseguir estrellas.

VISTE A THUD
18 looks con gorros de fiesta, coronas, sombreros de vaquero, cascos vikingos y más. 6 son gratis desde el inicio. Gana estrellas para desbloquear el resto, o elige ver un anuncio.

SIMPLE Y JUSTO
• Se juega totalmente sin conexión
• Controles con un solo pulgar
• Sin banners y sin anuncios obligatorios mientras juegas en un mapa. Puede aparecer un anuncio al cambiar de mapa
• 18 cosas y el mapa Parque de juguetes están abiertos desde el inicio. El resto se desbloquea jugando, o antes si eliges ver un anuncio

CÓMO SE JUEGA
1. Mantén el dedo sobre Thud, o sobre cualquier otra cosa, y arrastra para balancearlo
2. Suelta para lanzarlo. Cuanto más rápido mueves el dedo, más lejos vuela
3. Elige un juguete, un animal, un vehículo o un desastre de la bandeja y tócalo para activarlo

QUÉ LO HACE DIFERENTE
• Un ragdoll en 3D que se mantiene en pie, se cae y se vuelve a levantar
• Acción de juguete con física ragdoll: sin sangre, solo golpes, chillidos y confeti
• Un solo parque de juegos donde todo reacciona con todo

Los textos dentro del juego están en inglés.

Thud es un muñeco de vinilo suave con articulaciones esféricas y una cara grande, hecho para salir volando por su propio parque de juegos.

Si te gustan los juegos de ragdoll, los simuladores de física y los juegos sin internet para partidas cortas, Thudland es para ti. Primero lanza, después pregunta.""")
L["pt-BR"] = ("Parquinho ragdoll offline: agarre, gire e arremesse o Thud em 4 desastres", """Thudland é um ragdoll sandbox em 3D: agarre o Thud, gire ele no ar e solte. Física molenga, quatro desastres malucos, animais, veículos e quatro mapas, tudo offline.

AGARRE. GIRE. ARREMESSE.
Coloque um dedo no Thud e arraste. Ele balança, gira e rodopia com física ragdoll de verdade e sai voando pelo mapa assim que você solta. Depois ele se levanta sozinho e olha para você, pronto para o próximo arremesso.

Thudland é um jogo de física ragdoll feito para experimentos, um parquinho ragdoll de bolso. São 34 coisas na bandeja e cabem até 60 em um mapa: misture armas, animais, veículos e desastres no mesmo mapa e veja o que acontece com o Thud.

QUATRO DESASTRES MALUCOS
• Um tornado que suga tudo o que está por perto
• Um tsunami que varre a área de jogo
• Chuva de meteoros: rochas em chamas que quebram tudo o que atingem
• Um buraco negro que puxa tudo o que está perto

12 ARMAS DE BRINQUEDO
Luva de mola, martelo que apita, mangual de galinha, bomba de festa, canhão de confete, maça de travesseiro, lançador de desentupidor, luva magnética e mais. Cada uma bate, gruda, puxa ou lança do seu jeito.

ANIMAIS E VEÍCULOS
• Um touro que avança, uma cabra que dá cabeçadas e um avestruz que primeiro corre em círculos
• Coloque o Thud num kart, num monster truck ou num carrinho-foguete e bata com tudo

QUATRO MAPAS, DE DIA OU DE NOITE
Parque de brinquedos, fazenda, cidade praiana e cidade nevada. Cada mapa tem seu próprio cenário para bater: balanço e escorregador, celeiro e trator, cabanas de praia, bonecos de neve. Veja o sol se pôr, jogue sob a lua e ligue a chuva ou a neve quando quiser.

MONTE UMA CENA E DESTRUA
12 objetos para brincar: alinhe dominós, empilhe caixas e fardos de feno, coloque uma rampa, um trampolim e um alvo. Salve até três cenas, carregue uma depois e destrua tudo de novo. Toque em reiniciar e o Thud volta a ficar de pé; toque em limpar e o mapa fica vazio para a próxima ideia.

5 DESAFIOS QUE SE REVEZAM
Jogue o Thud lá no alto, acerte o alvo, derrube os dominós, derrube a torre e mande ele o mais longe que conseguir. Vença o relógio para ganhar estrelas.

VISTA O THUD
18 visuais com chapéus de festa, coroas, chapéus de cowboy, capacetes vikings e mais. 6 são grátis desde o começo. Ganhe estrelas para desbloquear o resto, ou escolha assistir a um anúncio.

SIMPLES E JUSTO
• Funciona totalmente offline, sem precisar de internet
• Controles com um polegar
• Sem banners e sem anúncios obrigatórios enquanto você joga em um mapa. Um anúncio pode aparecer ao trocar de mapa
• 18 coisas e o mapa Parque de brinquedos já vêm abertos. O resto é desbloqueado jogando, ou antes, se você escolher assistir a um anúncio

COMO JOGAR
1. Segure o Thud, ou qualquer outra coisa, e arraste para balançar
2. Solte para arremessar. Quanto mais rápido o dedo, mais longe ele voa
3. Escolha um brinquedo, um animal, um veículo ou um desastre na bandeja e toque nele para ativar

O QUE FAZ DIFERENÇA
• Um ragdoll em 3D que fica de pé sozinho, cai e se levanta de novo
• Ação de caixa de brinquedos com física ragdoll: sem sangue, só pancadas, guinchos e confete
• Um único parquinho onde tudo reage com tudo

Os textos dentro do jogo estão em inglês.

Thud é um boneco de vinil macio com articulações esféricas e um rosto grande, feito para ser arremessado pelo seu próprio parquinho.

Se você gosta de jogos de ragdoll, simuladores de física e jogos offline para partidas curtas, o Thudland é para você. Primeiro arremesse, depois pergunte.""")
L["fr-FR"] = ("Bac à sable ragdoll hors ligne : attrape, balance et lance Thud au chaos", """Thudland est un ragdoll sandbox en 3D : attrape Thud, fais-le tournoyer et lâche-le. Physique toute molle, quatre désastres délirants, des animaux, des véhicules et quatre cartes. Tout se joue hors ligne.

ATTRAPE. BALANCE. LANCE.
Pose un doigt sur Thud et fais glisser. Il ballotte, se balance et tournoie avec une vraie physique ragdoll, puis s'envole à travers la carte dès que tu le lâches. Ensuite il se relève tout seul et te regarde, prêt pour le prochain lancer.

Thudland est un jeu de physique ragdoll fait pour expérimenter, un bac à sable ragdoll de poche. 34 choses dans la barre, jusqu'à 60 sur une carte : mélange armes, animaux, véhicules et désastres sur une même carte et regarde ce qui arrive à Thud.

QUATRE DÉSASTRES DÉLIRANTS
• Une tornade qui aspire tout ce qui passe à sa portée
• Un tsunami qui balaie la zone de jeu
• Une pluie de météores : des rochers en feu qui cassent tout ce qu'ils touchent
• Un trou noir qui attire tout ce qui est proche

12 ARMES JOUETS
Gant à ressort, marteau couineur, fléau poulet, bombe de fête, canon à confettis, masse oreiller, lance-ventouse, gant magnétique et plus encore. Chacune frappe, colle, attire ou propulse à sa façon.

ANIMAUX ET VÉHICULES
• Un taureau qui charge, une chèvre qui donne des coups de tête et une autruche qui commence par courir en rond
• Installe Thud dans un kart, un monster truck ou un chariot-fusée et fonce dans le décor

QUATRE CARTES, DE JOUR COMME DE NUIT
Parc à jouets, ferme, ville de plage et ville enneigée. Chaque carte a son décor à percuter : une balançoire et un toboggan, une grange et un tracteur, des cabines de plage, des bonshommes de neige. Regarde le soleil se coucher, joue sous la lune et déclenche la pluie ou la neige quand tu veux.

CONSTRUIS UNE SCÈNE, PUIS CASSE-LA
12 objets pour t'amuser : aligne des dominos, empile des caisses et des bottes de foin, ajoute une rampe, un trampoline et une cible. Sauvegarde jusqu'à trois scènes, recharge-en une plus tard et casse tout à nouveau. Touche réinitialiser et Thud est de nouveau debout ; touche effacer et la carte est vide pour ta prochaine idée.

5 DÉFIS À TOUR DE RÔLE
Envoie Thud tout en haut, touche la cible, fais tomber les dominos, renverse la tour et lance-le le plus loin possible. Bats le chrono pour gagner des étoiles.

HABILLE THUD
18 looks avec chapeaux de fête, couronnes, chapeaux de cow-boy, casques vikings et plus encore. 6 sont gratuits dès le départ. Gagne des étoiles pour débloquer les autres, ou choisis de regarder une pub.

SIMPLE ET HONNÊTE
• Se joue entièrement hors ligne, sans connexion
• Commandes à un seul pouce
• Aucune bannière, et pas de pub imposée pendant que tu joues sur une carte. Une pub peut s'afficher quand tu changes de carte
• 18 choses et la carte Parc à jouets sont ouvertes dès le départ. Le reste se débloque en jouant, ou plus vite si tu choisis de regarder une pub

COMMENT JOUER
1. Appuie sur Thud, ou sur n'importe quel objet, et fais glisser pour le balancer
2. Lâche pour le lancer. Plus ton doigt va vite, plus il vole loin
3. Choisis un jouet, un animal, un véhicule ou un désastre dans la barre, puis touche-le pour le déclencher

CE QUI CHANGE TOUT
• Un ragdoll en 3D qui tient debout tout seul, tombe et se relève
• De l'action de coffre à jouets avec une physique ragdoll : pas de sang, juste des chocs, des couinements et des confettis
• Un seul terrain de jeu où tout réagit avec tout

Les textes du jeu sont en anglais.

Thud est un jouet en vinyle tout doux avec des articulations à rotule et un grand visage, conçu pour voler à travers son propre terrain de jeu.

Si tu aimes les jeux de ragdoll, les simulateurs de physique et les jeux hors ligne pour des parties courtes, Thudland est fait pour toi. Lance d'abord, pose les questions après.""")
L["id"] = ("Taman ragdoll offline: pegang, ayun, dan lempar Thud ke 4 bencana gila", """Thudland adalah ragdoll sandbox 3D: pegang Thud, ayunkan dia, lalu lepaskan. Fisika yang lentur, empat bencana gila, hewan, kendaraan, dan empat peta. Semuanya bisa dimainkan offline.

PEGANG. AYUN. LEMPAR.
Taruh satu jari di Thud lalu tarik. Dia terkulai, berayun, dan berputar dengan fisika ragdoll sungguhan, lalu terbang melintasi peta begitu kamu melepaskannya. Setelah itu dia bangun sendiri dan menatapmu, siap dilempar lagi.

Thudland adalah game fisika ragdoll untuk bereksperimen, taman bermain ragdoll di sakumu. Ada 34 benda di baki dan sampai 60 muat di satu peta: gabungkan senjata, hewan, kendaraan, dan bencana di satu peta, lalu lihat apa yang terjadi pada Thud.

EMPAT BENCANA GILA
• Tornado yang menyedot semua yang ada di dekatnya
• Tsunami yang menyapu area bermain
• Hujan meteor: batu menyala yang menghancurkan semua yang terkena
• Lubang hitam yang menarik semua benda di sekitarnya

12 SENJATA MAINAN
Sarung tinju pegas, palu berdecit, gada ayam, bom pesta, meriam konfeti, gada bantal, peluncur penyedot WC, sarung tangan magnet, dan lainnya. Masing-masing memukul, menempel, menarik, atau melontarkan dengan caranya sendiri.

HEWAN DAN KENDARAAN
• Banteng yang menyeruduk, kambing yang menanduk, dan burung unta yang berlari berputar dulu
• Dudukkan Thud di gokart, monster truck, atau mobil roket, lalu tabrakkan

EMPAT PETA, SIANG ATAU MALAM
Taman Mainan, Peternakan, Kota Pantai, dan Kota Salju. Tiap peta punya benda sendiri untuk ditabrak: ayunan dan perosotan, lumbung dan traktor, pondok pantai, manusia salju. Lihat matahari terbenam, main di bawah bulan, dan nyalakan hujan atau salju kapan saja.

BANGUN ADEGAN, LALU HANCURKAN
12 benda untuk dimainkan: susun domino, tumpuk peti dan jerami, tambahkan ramp, trampolin, dan papan target. Simpan sampai tiga adegan, buka salah satunya nanti, lalu hancurkan lagi. Ketuk reset dan Thud berdiri lagi; ketuk bersihkan dan peta kosong untuk ide berikutnya.

5 TANTANGAN BERGILIR
Lempar Thud setinggi mungkin, kenai target, robohkan domino, runtuhkan menara, dan lontarkan dia sejauh mungkin. Kalahkan waktu untuk mendapat bintang.

DANDANI THUD
18 tampilan dengan topi pesta, mahkota, topi koboi, helm viking, dan lainnya. 6 gratis sejak awal. Kumpulkan bintang untuk membuka sisanya, atau pilih menonton iklan.

SEDERHANA DAN ADIL
• Bisa dimainkan sepenuhnya offline, tanpa internet
• Kontrol dengan satu jempol
• Tanpa iklan banner, dan tanpa iklan paksa saat kamu bermain di sebuah peta. Iklan bisa muncul saat kamu berganti peta
• 18 benda dan peta Taman Mainan terbuka sejak awal. Sisanya terbuka saat kamu bermain, atau lebih cepat jika kamu memilih menonton iklan

CARA BERMAIN
1. Tekan Thud, atau benda apa pun, lalu tarik untuk mengayunkannya
2. Lepaskan untuk melempar. Makin cepat jarimu bergerak, makin jauh dia terbang
3. Pilih mainan, hewan, kendaraan, atau bencana dari baki, lalu ketuk untuk mengaktifkannya

YANG MEMBUATNYA BEDA
• Ragdoll 3D yang bisa berdiri sendiri, jatuh, lalu bangun lagi
• Aksi kotak mainan dengan fisika ragdoll: tanpa darah, hanya benturan, decitan, dan konfeti
• Satu taman bermain tempat semua benda saling bereaksi

Teks di dalam game berbahasa Inggris.

Thud adalah mainan vinyl lembut dengan sendi bola dan wajah besar, dibuat untuk dilempar ke seluruh taman bermainnya sendiri.

Kalau kamu suka game ragdoll, simulator fisika, dan game offline untuk main sebentar, Thudland cocok untukmu. Lempar dulu, tanya belakangan.""")
L["th"] = ("สนามเล่น ragdoll ออฟไลน์: จับ เหวี่ยง โยน Thud ใส่ภัยพิบัติ 4 แบบ", """Thudland คือเกม ragdoll sandbox แบบ 3D: จับ Thud เหวี่ยงไปมา แล้วปล่อยมือ ฟิสิกส์ตัวอ่อนปวกเปียก ภัยพิบัติสุดป่วนสี่แบบ สัตว์ ยานพาหนะ และแผนที่สี่แบบ เล่นออฟไลน์ได้ทั้งหมด

จับ เหวี่ยง โยน
วางนิ้วบน Thud แล้วลาก เขาจะห้อยต่องแต่ง แกว่ง และหมุนด้วยฟิสิกส์ ragdoll ของจริง แล้วลอยข้ามแผนที่ทันทีที่คุณปล่อยมือ จากนั้นเขาจะลุกขึ้นยืนเองและหันมามองคุณ พร้อมสำหรับการโยนครั้งต่อไป

Thudland คือเกมฟิสิกส์ ragdoll สำหรับการทดลอง เป็นสนามเล่น ragdoll ในมือคุณ มีของในถาด 34 อย่าง และวางในแผนที่เดียวได้ถึง 60 ชิ้น: ผสมอาวุธ สัตว์ ยานพาหนะ และภัยพิบัติไว้ในแผนที่เดียวกัน แล้วดูว่าจะเกิดอะไรขึ้นกับ Thud

ภัยพิบัติสุดป่วนสี่แบบ
• พายุทอร์นาโดที่ดูดทุกอย่างที่อยู่ใกล้
• สึนามิที่กวาดทั่วลานเล่น
• ฝนดาวตก: หินติดไฟที่พังทุกอย่างที่โดน
• หลุมดำที่ดึงทุกอย่างรอบตัวเข้าไป

อาวุธของเล่น 12 ชิ้น
นวมสปริง ค้อนเสียงปี๊บ ลูกตุ้มไก่ ระเบิดปาร์ตี้ ปืนใหญ่กระดาษสี กระบองหมอน เครื่องยิงที่ปั๊มส้วม ถุงมือแม่เหล็ก และอีกมากมาย แต่ละชิ้นตี ติด ดึง หรือดีดในแบบของตัวเอง

สัตว์และยานพาหนะ
• วัวกระทิงที่พุ่งชน แพะที่ขวิด และนกกระจอกเทศที่วิ่งวนก่อนพุ่งใส่
• ให้ Thud ขับโกคาร์ต รถมอนสเตอร์ทรัค หรือรถจรวด แล้วชนให้กระจาย

แผนที่สี่แบบ กลางวันหรือกลางคืน
สวนของเล่น ฟาร์ม เมืองชายหาด และเมืองหิมะ แต่ละแผนที่มีฉากให้ชนไม่ซ้ำกัน: ชิงช้ากับสไลเดอร์ โรงนากับรถแทรกเตอร์ กระท่อมริมหาด ตุ๊กตาหิมะ ดูพระอาทิตย์ตก เล่นใต้แสงจันทร์ และเปิดฝนหรือหิมะได้ทุกเมื่อ

สร้างฉาก แล้วทำลายมัน
ของเล่นประกอบฉาก 12 ชิ้น: เรียงโดมิโน ซ้อนลังและก้อนฟาง เพิ่มทางลาด แทรมโพลีน และเป้า บันทึกได้สูงสุดสามฉาก เปิดฉากเดิมทีหลังแล้วพังมันอีกรอบ แตะรีเซ็ตแล้ว Thud จะกลับมายืน แตะล้างแล้วแผนที่จะว่างสำหรับไอเดียต่อไป

5 ภารกิจสลับกันไป
เหวี่ยง Thud ให้สูงลิ่ว ปาให้โดนเป้า ล้มโดมิโน พังหอคอย และโยนเขาให้ไกลที่สุด ทำให้ทันเวลาเพื่อรับดาว

แต่งตัวให้ Thud
18 ลุค ทั้งหมวกปาร์ตี้ มงกุฎ หมวกคาวบอย หมวกไวกิ้ง และอีกมากมาย ฟรี 6 ลุคตั้งแต่เริ่ม สะสมดาวเพื่อปลดล็อกที่เหลือ หรือเลือกดูโฆษณา

เรียบง่ายและแฟร์
• เล่นออฟไลน์ได้เต็มรูปแบบ ไม่ต้องใช้อินเทอร์เน็ต
• ควบคุมด้วยนิ้วเดียว
• ไม่มีโฆษณาแบนเนอร์ และไม่มีโฆษณาบังคับดูขณะเล่นในแผนที่ อาจมีโฆษณาเมื่อคุณเปลี่ยนแผนที่
• เปิดให้เล่นตั้งแต่แรก 18 อย่างและแผนที่สวนของเล่น ที่เหลือปลดล็อกได้ด้วยการเล่น หรือเร็วขึ้นถ้าคุณเลือกดูโฆษณา

วิธีเล่น
1. กดค้างที่ Thud หรือสิ่งของใดก็ได้ แล้วลากเพื่อเหวี่ยง
2. ปล่อยมือเพื่อโยน ยิ่งนิ้วเร็ว เขายิ่งลอยไกล
3. เลือกของเล่น สัตว์ ยานพาหนะ หรือภัยพิบัติจากถาด แล้วแตะเพื่อใช้งาน

อะไรที่ไม่เหมือนใคร
• ragdoll แบบ 3D ที่ยืนได้เอง ล้มแล้วลุกขึ้นใหม่
• ความป่วนแบบกล่องของเล่นด้วยฟิสิกส์ ragdoll ไม่มีเลือด มีแต่เสียงกระแทก เสียงปี๊บ และกระดาษสี
• สนามเล่นเดียวที่ทุกอย่างมีปฏิกิริยาต่อกัน

ข้อความในเกมเป็นภาษาอังกฤษ

Thud คือของเล่นไวนิลนุ่ม ๆ ที่มีข้อต่อแบบลูกบอลและใบหน้าใหญ่ ถูกสร้างมาเพื่อโดนโยนไปทั่วสนามเด็กเล่นของเขาเอง

ถ้าคุณชอบเกม ragdoll เกมจำลองฟิสิกส์ และเกมออฟไลน์ที่เล่นได้ในไม่กี่นาที Thudland เหมาะกับคุณ โยนก่อน แล้วค่อยถามทีหลัง""")
L["vi"] = ("Sân chơi ragdoll offline: nắm, vung và ném Thud vào 4 thảm họa điên rồ", """Thudland là game ragdoll sandbox 3D: nắm lấy Thud, vung cậu ấy thật mạnh rồi thả tay. Vật lý ragdoll mềm dẻo, bốn thảm họa điên rồ, động vật, xe cộ và bốn bản đồ, chơi hoàn toàn offline.

NẮM. VUNG. NÉM.
Đặt một ngón tay lên Thud và kéo. Cậu ấy lắc lư, đung đưa và xoay tròn với vật lý ragdoll thật, rồi bay vút qua bản đồ ngay khi bạn thả tay. Sau đó cậu ấy tự đứng dậy và nhìn bạn, sẵn sàng cho cú ném tiếp theo.

Thudland là game vật lý ragdoll để thỏa sức thí nghiệm, một sân chơi ragdoll trong túi bạn. Có 34 món trong khay và tối đa 60 món trên một bản đồ: kết hợp vũ khí, động vật, xe cộ và thảm họa trên cùng một bản đồ rồi xem chuyện gì xảy ra với Thud.

BỐN THẢM HỌA ĐIÊN RỒ
• Lốc xoáy cuốn bay mọi thứ ở gần
• Sóng thần quét qua khu vực chơi
• Mưa thiên thạch: những tảng đá bốc lửa đập vỡ mọi thứ chúng chạm vào
• Hố đen hút mọi thứ ở gần

12 VŨ KHÍ ĐỒ CHƠI
Găng lò xo, búa kêu chít chít, chùy gà, bom tiệc tùng, đại bác hoa giấy, chùy gối, súng phóng thụt bồn cầu, găng nam châm và nhiều món khác. Mỗi món đánh, dính, hút hoặc phóng theo cách riêng.

ĐỘNG VẬT VÀ XE CỘ
• Bò đực húc tới, dê húc đầu và đà điểu chạy vòng vòng trước khi lao vào
• Cho Thud ngồi xe go-kart, xe tải quái vật hoặc xe tên lửa rồi đâm thật đã

BỐN BẢN ĐỒ, NGÀY HOẶC ĐÊM
Công viên đồ chơi, nông trại, thị trấn biển và thị trấn tuyết. Mỗi bản đồ có cảnh vật riêng để đâm vào: xích đu và cầu trượt, nhà kho và máy kéo, chòi bãi biển, người tuyết. Ngắm mặt trời lặn, chơi dưới ánh trăng và bật mưa hoặc tuyết bất cứ lúc nào.

DỰNG CẢNH RỒI PHÁ TAN
12 đạo cụ để chơi: xếp domino, chồng thùng gỗ và kiện rơm, thêm dốc, bạt nhún và bia ngắm. Lưu tối đa ba cảnh, mở lại một cảnh sau đó rồi phá tan lần nữa. Chạm đặt lại là Thud đứng dậy; chạm xóa là bản đồ trống cho ý tưởng tiếp theo.

5 THỬ THÁCH LUÂN PHIÊN
Tung Thud lên thật cao, ném trúng bia, làm đổ domino, đánh sập tháp và phóng cậu ấy đi xa nhất có thể. Thắng đồng hồ để nhận sao.

THAY ĐỒ CHO THUD
18 bộ trang phục với mũ tiệc, vương miện, mũ cao bồi, mũ viking và nhiều hơn nữa. 6 bộ miễn phí ngay từ đầu. Giành sao để mở khóa phần còn lại, hoặc tự chọn xem quảng cáo.

ĐƠN GIẢN VÀ CÔNG BẰNG
• Chơi hoàn toàn offline, không cần mạng
• Điều khiển bằng một ngón tay
• Không có banner, không có quảng cáo ép xem khi bạn đang chơi trong một bản đồ. Quảng cáo có thể xuất hiện khi bạn đổi bản đồ
• 18 món và bản đồ Công viên đồ chơi mở sẵn từ đầu. Phần còn lại mở khóa khi bạn chơi, hoặc sớm hơn nếu bạn chọn xem quảng cáo

CÁCH CHƠI
1. Giữ ngón tay lên Thud hoặc bất kỳ món đồ nào rồi kéo để vung
2. Thả tay để ném. Ngón tay càng nhanh, cậu ấy bay càng xa
3. Chọn đồ chơi, động vật, xe hoặc thảm họa trong khay rồi chạm để kích hoạt

ĐIỀU LÀM NÊN KHÁC BIỆT
• Ragdoll 3D biết tự đứng, ngã rồi lại đứng dậy
• Pha hành động kiểu hộp đồ chơi với vật lý ragdoll: không máu me, chỉ có va chạm, tiếng chít chít và hoa giấy
• Một sân chơi nơi mọi thứ tác động lẫn nhau

Chữ trong game là tiếng Anh.

Thud là một món đồ chơi vinyl mềm có khớp cầu và khuôn mặt to, sinh ra để bị ném khắp sân chơi của riêng mình.

Nếu bạn thích game ragdoll, game mô phỏng vật lý và game offline chơi nhanh vài phút, Thudland dành cho bạn. Ném trước, hỏi sau.""")
for k, (s, f) in L.items():
    assert len(T) <= 30 and len(s) <= 80 and len(f) <= 4000, (k, len(s), len(f))
    json.dump({"locale": k, "title": T, "short": s, "full": f, "version": "1.0"}, open(f"{out}/{k}.json", "w"), ensure_ascii=False, indent=1)
    print(k, len(T), len(s), len(f), f.lower().count("ragdoll"))
