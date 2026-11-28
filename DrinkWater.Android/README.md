# DrinkWater Ritual Android

Natívna Android appka v `.NET for Android` (`net10.0-android`).

## Co vie

- denny ciel vody a priebezny progres
- rychle pridavanie 150 / 250 / 330 / 500 ml
- manualny pitny rezim
- orientacny odhad ciela podla pravidiel aplikacie a udajov z dotaznika
- transparentny rozpis faktorov, z ktorych sa ciel sklada
- zachovanie ulozeneho ciela pri oznacenom obmedzeni tekutin, ochoreni obliciek alebo srdca
- ilustracny wellness profil `vata/pitta/kapha`, ktory neovplyvnuje objem ciela
- historia pitia po dnoch
- 7 a 30 dnove statistiky: priemer, aktivne dni, splneny ciel, konzistentnost
- lokalne ukladanie nastaveni
- planovanie Android upozorneni cez `AlarmManager`

## Prve pouzitie

Spodna lista prepina styri samostatne stranky. **Dnes** obsahuje iba aktualny
zaznamenany objem, ciel, dalsiu pripomienku a rychly zapis. **Historia** obsahuje
statistiky a vstup do podrobnych prehladov. **Profil** obsahuje volitelny dotaznik
a jeho vysledok. **Viac** obsahuje manualny ciel, upozornenia, vlastne pripomienky,
zalohy, navod a otvorenie systemovych nastaveni. Lista zostava dostupna pri posuvani
obsahu. Prepinanie stranok samo neuklada rozpracovany dotaznik; jeho polia
zostavaju vyplnene pri prepinani, az kym neopustis alebo znovu neotvoris aktivitu.
Nova sekcia sa otvori od zaciatku. Po obnove aktivity sa zachova vybrana sekcia.
Pri velkom pisme na uzkom telefone sa navigacia rozlozi do dvoch riadkov.

1. Otvor **Viac** a v casti "Manualny rezim" zadaj svoj denny ciel.
   Stlac "Ulozit manualny rezim". Rozsah 500 az 5000 ml je technicky limit
   vstupu, nie zdravotne odporucanie. Orientacny dotaznik je volitelny.
2. Na stranke **Dnes** zapis vodu tlacidlom napr. "+250 ml". Dnesny sucet a percento ciela
   sa aktualizuju; upozornenia na zapis nepotrebujes. Pri omyle tlacidlo
   vymazania dneska po potvrdeni vymaze vsetky dnesne davky, nie iba poslednu.
3. Vo **Viac**, v casti "Upozornenia", zvol rezim, vypln zobrazene casy a stlac ulozenie
   nastavenia. Ak Android vyziada povolenie, rozhodni sa v systemovom dialogu.
   Pri zamietnuti mozes nadalej zapisovat vodu. Dalsi termin je viditelny
   na hlavnej obrazovke; priblizne alarmy mozu meskat.
4. "Moje pripomienky" vo **Viac** sluzia na samostatne nazvy/poznamky s casmi a dnami.
   Nepotvrdzuju uzitie lieku ani nezapisuju vodu. **Historia** a "Podrobne prehlady a grafy" zobrazuju
   prehlady zaznamenaneho objemu; chybajuci zaznam nie je dokazom, ze si nepil.
5. Pred vymazanim dat alebo vymenou telefonu otvor vo **Viac** "Export a zaloha historie"
   a vytvor JSON zalohu. CSV je prehlad historie, nie format na obnovu.

### Navod priamo v aplikacii

Vo **Viac** otvor **Navod na pouzivanie**. Sest rozbalovacich tem vysvetluje
zaciatok, denny zapis a historiu, volitelny profil, pripomienky, zalohu a riesenie
problemov. Tuknutim na nazov temu rozbalis alebo zbalíš; spat sa vratis tlacidlom
v telefone alebo tlacidlom na konci navodu. Pri otoceni obrazovky sa otvorene
temy zachovaju. Navod nic nenastavuje ani nemeni tvoje data. Text je dostupny
aj bez internetoveho pripojenia a opisuje nativnu aplikaciu; PWA ma vlastne data.

Podrobne [pravidla pripomienok](REMINDERS.md) a [aktualna architektura](../docs/ARCHITECTURE.md)
opisujú implementovane spravanie a jeho obmedzenia. Build uvedeny nizsie
vytvara lokalny Debug balík; instalacia, podpis vydania a distribucia su
samostatne kroky. Lokalna instalacia do emulatora nie je publikovanim ani
overenim fyzickeho telefonu.

## Build

Projekt pouziva SDK 10.0.403 pripnute v korenovom `global.json`, Android workload
36.1.118 a JDK 21.0.8. Na Janovom PC ide o toolchain Visual Studio 2026.
Bezny build z tohto adresara:

```powershell
dotnet build DrinkWater.Android.csproj -f net10.0-android --no-incremental -warnaserror
```

## APK

Po builde je debug APK tu:

- `bin/Debug/net10.0-android/com.companyname.DrinkWater.Android-Signed.apk`

Na vytvorenie Debug APK so zabalenymi assemblies pouzi:

```powershell
dotnet build DrinkWater.Android.csproj -t:SignAndroidPackage --no-incremental -warnaserror -p:EmbedAssembliesIntoApk=true
```

Prikaz nic neinstaluje na telefon. SDK, obnovu workloadov na cistom CLI hoste
a rozsah CI opisuje [korenovy navod](../README.md#toolchain-and-ci).
Build vyzaduje nulovy pocet varovani; dve lokalne vynimky `CA1422` ponechavaju
starsiu notifikacnu API vetvu pre Android 7. Nie su potvrdenim funkcnosti na zariadeni.

Pri lokalnej aktualizacii cez `adb install -r` musi novy APK pouzivat rovnaky
debug podpis ako nainstalovana verzia. Rozne vyvojove prostredia mozu pouzivat
rozne lokalne debug kluce. Chybu `INSTALL_FAILED_UPDATE_INCOMPATIBLE` ries pouzitim
povodneho debug kluca; automaticka odinstalacia by mohla vymazat historiu.
Podpisove kluce nepatria do repozitara.

## Denny zaznam a manualny rezim

Zapis vody patri miestnemu kalendarnemu dnu v telefone. Pri prvom zapise,
ulozeni planu alebo obnoveni obrazovky po polnoci zacne novy den od nuly.
Ak sa po zmene hodin alebo casoveho pasma vratis na uz evidovany datum,
appka pouzije jeho ulozeny sucet a davky. Povodne datumy ani ciele inych
dni sa neprepisuju. Ulozenie noveho planu zmeni ciel iba aktualnemu dnu.
Vymazanie dneska vymaze jeho sucet aj davky; ostatne dni zostanu.

Ulozenie rezimu upozorneni, manualneho planu, dotaznika aj obnovovanie
obrazovky najprv nacita aktualne ulozene udaje. Zmena sa vykona a ulozi
spolocnou serializovanou operaciou v procese aplikacie. Starsi obsah obrazovky
tak neprepise davku pridanu receiverom. Zapis 250 ml z upozornenia a spotrebovanie
jeho jednorazoveho tokenu sa ukladaju spolu; opakovanie rovnakej akcie neprida
dalsiu davku. Toto nie je transakcia so systemom alarmov alebo notifikacii.

Historia uchovava najviac 120 dennych zaznamov: aktualny den a 119 dalsich
najnovsich datumov. Zaznamy po zmene hodin mozu mat aj datum, ktory je
podla sucasnych hodin v buducnosti; do aktualnych statistik sa nezapocitaju.

Manualny ciel musi byt 500 az 5000 ml, pocet pripomienok 1 az 16.
Zaciatok a koniec zadaj ako HH:mm (00:00 az 23:59); koniec musi byt
neskor v rovnakom dni. Rozsah cez polnoc nie je podporovany. Neplatny
vstup zobrazi chybu a nezmeni ulozeny plan ani historiu.

## Orientacny odhad a zdravotne obmedzenia

Tlacidlo "Vypocitat a pouzit odhad" bez oznacenych zdravotnych obmedzeni
prepise ciel a denny plan podla pravidiel aplikacie. Koeficienty modelu nie
su klinicky overene; vysledok nepotvrdzuje zdravotnu potrebu tekutin ani
vhodnost ciela. Elementove percenta su ilustracne a nemeraju zdravie.

Ak oznacis "Mam lekarom obmedzene tekutiny", "Ochorenie obliciek" alebo
"Ochorenie srdca alebo opuchy", vypocet nepouzije automaticky odhad.
Ponecha ulozeny ciel, pocet pripomienok a casovy rozsah. Zobrazi vysvetlenie,
ze ulozena hodnota nie je novym odporucanim; moze pochadzat aj z predvoleneho
nastavenia alebo starsieho odhadu. Hodnota 2500 ml sa uz nepouziva ako
automaticky strop pri tychto obmedzeniach.

Na zmenu ciela pouzi manualny rezim a hodnotu dohodnutu s lekarom.
Technicky rozsah vstupu 500 az 5000 ml nie je zdravotnym odporucanim;
hodnotu mimo neho aplikacia nepodporuje, nenahradzaj ju najblizsou hranicou.
Samotne zaskrtnutie policka sa ulozi pri stlaceni tlacidla vypoctu.
Ak vsetky tri obmedzenia odznacis, dalsi vyslovne spusteny vypocet opat
pouzije odhad. Existujuce pripomienky sa pri oznaceni obmedzenia automaticky
nevypinaju; ich rezim mozes zmenit v casti Upozornenia.

Pri nacitani udajov zo starsej verzie sa odstraní ulozeny vysledok odhadu,
ak jeho texty nemaju aktualny format. Odstrania sa aj jeho odvodené cisla a
elementovy profil, aby sa starsia hodnota nezobrazovala ako aktualne odporucanie.
Vysledok potom ukaze "Bez odhadu" a vysvetlenie odstranenia. Ulozeny denny
ciel, casovy plan, dotaznik, historia a runtime udaje pripomienok sa tym nemenia;
novy vypocet sa automaticky nespusta. Ak chces novy odhad, spusti ho vyslovne
v **Profil**. Pri zdravotnom obmedzeni nadalej zostava manualny ciel zachovany.

Nacitavanie upravi odvodené udaje len v pamati; dalsia bezna operacia ich
ulozi spolocne s ostatnym stavom. Ciste citanie nic neprepise a kopia povodnych
dat nadalej exportuje skutocny ulozeny obsah. Novy vyslovny vypocet ulozi
aktualny format textov a pri dalsom nacitani sa zachova. Platí to pre nativnu
Android aplikaciu; PWA ma samostatny dotaznik aj data.

Regresne testy `DataChecks` kontroluju kazde obmedzenie aj ich kombinacie,
zachovanie cielov 500/1000/2500/5000 ml, casoveho planu a historie,
opakovany vypocet po ulozeni/nacitani a vypocet bez oznacenych obmedzeni.
Kontroly uloziska navyse overuju stare/chybajuce aj nezname verzie textov,
zachovanie celeho zvysku stavu, opakovane nacitanie a ponechanie noveho vysledku.
Na telefone treba overit: ulozit manualny ciel 1000 ml, oznacit kazde z troch
obmedzeni a spustit vypocet. Ciel musi zostat 1000 ml a vysledok musi
oznamit, ze odhad nebol pouzity. Over aj opatovne otvorenie aplikacie.

## Rychly zapis z upozornenia

Rozbal upozornenie a stlac "Vypite 250 ml". Akcia zapise objem aj aktualny cas,
zavrie upozornenie a preplanuje dalsiu kontrolu. Tuknutie na telo otvori appku.
Jedno upozornenie moze zapisat iba jednu davku. Starsie nahradene akcie sa ignoruju.

Overenie na telefone:

1. Povol upozornenia a zapni pripomienky v dennom casovom rozsahu.
2. Po prijati upozornenia pouzi "Vypite 250 ml" bez otvorenia appky.
3. Otvor appku a skontroluj narast o 250 ml aj historiu.
4. Pri dosiahnuti ciela skontroluj, ze dalsia kontrola je az na dalsi den.

Alarmy su priblizne; usporny rezim Androidu ich moze oneskorit.

## Moje pripomienky

Na hlavnej obrazovke otvor "Moje pripomienky". Kazda ma nazov, volitelnu
poznamku, 1 az 16 roznych casov HH:mm oddelenych ciarkou a vybrane dni tyzdna.
Mozes ju upravit, vypnut alebo odstranit. Zoznam ma limit 100 poloziek.
Pri pokuse ulozit 101. polozku zostane editor otvoreny s chybou; povodny
zoznam sa nezmeni. Existujucu polozku mozes upravit aj pri plnom zozname.
Funguje nezavisle od vody, denneho ciela a vypnutia pitnych pripomienok.
Upozornenie otvori ich zoznam; nezapisuje vodu ani potvrdenie uzitia.

Aj tieto alarmy su priblizne. Po restarte, aktualizacii a zmene casu sa
obnovuju. Oneskorena pripomienka z predosleho dna sa uz nezobrazi. Cas,
ktory pri jarnom posune hodin neexistuje, sa presunie na prvu platnu minutu.
Pri jesennom opakovani hodiny sa pouzije neskorsi vyskyt (v Bratislave
standardny cas, jedno upozornenie). Porovnavaju sa aj UTC okamihy, aby
sa termin nestratil pri otvoreni medzi prvym a druhym vyskytom hodiny.

JSON zaloha verzie 2 obsahuje aj vlastne pripomienky a ich poznamky.
Pri importe musi zaloha obsahovat format, verziu a historiu. Pri verzii 2
musi obsahovat aj zoznam vlastnych pripomienok. Chybajuce polia import odmietne
pred potvrdenim obnovy.
Obnova nahradi oba zoznamy a vsetky pripomienky vypne. Zaloha verzie 1
sa da nacitat, ale kedze vlastne pripomienky neobsahuje, ich zoznam vymaze.
CSV nadalej obsahuje iba pitnu historiu.

## Sukromie a systemove zalohovanie

Android appka pouziva politiku rucnych zaloh. `allowBackup=false` vypina
systemove cloudove zalohovanie; `backup_rules.xml` pre Android 7 az 11
a `data_extraction_rules.xml` pre Android 12+ navyse vylucuju vsetky datove
oblasti appky z cloudu a prenosu medzi zariadeniami. Zahŕňa to zdravotny
dotaznik, historiu, vlastne pripomienky aj docasne tokeny a terminy alarmov.
Samotne `allowBackup=false` nemusi na niektorych zariadeniach blokovat
prenos medzi telefonmi, preto su nastavene aj samostatne pravidla.
Podklad: [Android Auto Backup](https://developer.android.com/identity/data/autobackup).

Pred odinstalovanim, vymazanim dat appky alebo vymenou telefonu vytvor
JSON zalohu a skontroluj jej citatelnost. Bez rucnej zalohy nie je z tejto
aplikacie zabezpecena obnova stratenej historie. Aktualizacia nemení
existujuce miestne data, ale nevymaze kopie, ktore uz mohol vytvorit
predchadzajuci system alebo pouzivatel. Tie sa spravuju v prislusnom ulozisku.
Pravidla nie su sifrovanim miestnych dat ani exportov; chrania rozsah
systemoveho zalohovania. Spravanie skutocneho backup transportu a prenosu
treba overit na konkretnych verziach Androidu a zariadeniach vyrobcov.

Rucny JSON obsahuje dennu historiu, ciel, frekvenciu, denne casove rozpatie,
vecerny cas a vlastne pripomienky s poznamkami. Neobsahuje meno, datum
narodenia, zdravotne odpovede, vypocitane odporucania, povolenia, tokeny
ani rozpracovane terminy alarmov. Poznamka pripomienky vsak moze obsahovat
citlive udaje, ktore si do nej napisal. CSV obsahuje iba pitnu historiu.
Oba formaty su citatelne bez hesla. Zvoleny poskytovatel suborov ich moze
synchronizovat do cloudu nezavisle od systemovej zalohy appky.

Obnova ponecha platny miestny zdravotny dotaznik cieloveho telefonu; na novej
instalacii zostanu predvolene odpovede. Dotaznik skontroluj a vypln znova
podla potreby. Obnovene pripomienky zostanu vypnute. Stare vodne aj vlastne
tokeny a mapy terminov sa pri zapise odstrania a dalsie terminy sa vytvoria
az po opatovnom zapnuti. Ak obnovu zrusis alebo subor neprejde kontrolou,
historia ani pripomienky sa nenahradia.

Pri JSON exporte aj importe sa kontroluju rovnake pravidla manualneho
planu a konzistencia historie. Poskodene miestne nastavenia vratane
neplatneho casoveho rozsahu pozastavia bezne zapisovanie; pouzi postup obnovy
nizsie. Import ponecha povodne datumy
zaznamov aj po zmene hodin dozadu. Uz skor poskodene sucty sa automaticky
nedopocitavaju; zaloha so suctom davok vyssim nez denny sucet sa odmietne.

Postup: otvor "Export a zaloha historie", zvol "Ulozit zalohu JSON"
a vyber umiestnenie. Pri obnove zvol "Obnovit zalohu", vyber subor
(najviac 4 MiB = 4 194 304 bajtov vratane UTF-8 BOM), skontroluj prehlad a potvrd nahradenie. Zrusenie potvrdenia
ponecha povodne data. Subory nie su sifrovane; po obnove treba pripomienky
zapnut znova. Vyber suboru a skutocne ulozenie/obnovu treba overit na Androide.
Rovnaky limit plati pre JSON export; nadlimitny obsah sa odmietne pred zapisom
do vybraneho suboru. Vyber suborov uz mohol vytvorit prazdny subor; ten nie je
platnou zalohou. Pri velkej historii zostava dostupny CSV export, ktory sa
vsak neda pouzit na obnovu appky.

Overenie na telefone pred beznym pouzivanim:

1. Nastav rannu a vecernu pripomienku, vybrane dni a dve pripomienky v rovnaky cas.
2. Vypni pitne pripomienky a over, ze vlastne nadalej prichadzaju.
3. Skus upravu, vypnutie a odstranenie pred dorucenim aj po nom.
4. Over zamknuty telefon, usporny rezim, restart a zmenu casoveho pasma.
5. Zakaz a znovu povol upozornenia, otvor appku a over obnovenie planu.
6. Exportuj/obnov novu aj staru JSON zalohu a over nahradenie a vypnutie pripomienok.
7. Pri dennej kontrole sleduj, ze opakovane otvorenie nemení termin;
   zapis vody ho ma posunut. Over aj oneskorene dorucenie v dennom rozsahu.
8. Over 100 vlastnych pripomienok, odmietnutie 101. polozky s chybou v editore,
   upravu pri plnom zozname a pridanie po odstraneni jednej polozky.

Logicke kontroly: `dotnet run --project ../verification/ReminderChecks/ReminderChecks.csproj`.

Regresne kontroly dna, manualneho planu a zaloh:
`dotnet run --project ../verification/DataChecks/DataChecks.csproj`.
Oba prikazy v tejto casti sa spustaju z adresara `DrinkWater.Android`.
Datove testy pouzivaju pevne casy a synteticke data bez zmeny hodin telefonu.
Kontroluju aj vylucenia v oboch systemovych formatoch, rozsah rucneho JSON,
obnovu v1/v2, zrusenie pripravy bez mutacie povodnych dat, neplatne subory
a spolocny velkostny limit. Po Android builde mozes z korena repozitara overit
aj vysledny manifest:

```powershell
dotnet run --project verification/DataChecks/DataChecks.csproj -- --manifest DrinkWater.Android/obj/Debug/net10.0-android/android/AndroidManifest.xml
```

Tato kontrola cita konfiguraciu a spusta datove modely; nevykonava zalohu
ani restore prostrednictvom Android systemu alebo vyberu suborov.

## Ked nieco nefunguje

| Situacia | Postup |
| --- | --- |
| Upozornenie neprislo | Over rezim, denny rozsah, splnenie ciela a povolenie. Otvor "Nastavenia upozorneni v telefone" a skontroluj aj konkretne kanaly vody a vlastnych pripomienok. Android ich moze oneskorit. |
| Neplatny manualny plan | Chyba zostane pri oznacenom poli. Oprav cisla alebo casy HH:mm, koniec musi byt neskor v rovnakom dni; potom ulozenie zopakuj. |
| 101. vlastna pripomienka | Editor ponecha chybu. Odstran inu polozku alebo uprav existujucu; povodny zoznam sa nezmeni. |
| Zaloha sa neda nacitat | Over JSON v1/v2, limit 4 MiB a format. Pri kontrole sa data nenahradia. Stary nesulad suctov sa automaticky neopravuje. |
| Po obnove nie su pripomienky | Je to zamer: voda aj vlastne pripomienky su vypnute, treba ich znova zapnut. Miestny dotaznik sa neprenasa zo zalohy. |
| Po zmene datumu je iny sucet | Aplikacia pouzije miestny datum a jeho ulozeny zaznam, ak este patri do 120 zaznamov historie. Datum udalosti neposuva spatne. |

## Ked je ulozisko poskodene

Iba chybajuci kluc stavu znamena prve spustenie. Prazdny, neplatny alebo
nekonzistentny ulozeny JSON sa automaticky nenahradi novym stavom. Hlavna
obrazovka a podrobne prehlady zobrazia "Udaje nie su dostupne" a bezne zapisovanie
sa pozastavi. Vodny receiver pri chybe nezapise davku ani nevytvori nahradnu
historiu. Nejde o potvrdenie priciny chyby; nedostupne ulozisko moze hlasit
aj chybu citania alebo zapisu. Data appky zatial nemaz.

1. Otvor "Export a obnova dat" a "Ulozit kopiu povodnych dat (citlive)".
   Rovnaka volba je aj na beznej obrazovke zaloh. Format `DrinkWaterRecovery`
   obsahuje povodne retazce `AppStateJson` a `CustomRemindersJson`, vratane
   poskodeneho obsahu. Na rozdiel od beznej JSON zalohy moze obsahovat meno,
   datum narodenia a zdravotne odpovede. Nie je sifrovany; poskytovatel suborov
   ho moze synchronizovat. Nepublikuj ho ani ho neposielaj ako bezny priklad.
2. Ak mas platnu JSON zalohu `DrinkWater` v1/v2, zvol "Obnovit zalohu".
   Potvrdenie pri poskodenom stave vyslovne upozorni, ze sa miestny dotaznik
   neda zachovat a pouziju sa predvolene odpovede. Zrusenie nic nenahradi.
   Poskodeny povodny zoznam vlastnych pripomienok nebrani obnove platnej zalohy.
3. Po potvrdenej obnove sa obe kolekcie nahradia spolu a pripomienky zostanu
   vypnute. Vrat sa a stlac "Skusit nacitat znova"; skontroluj historiu,
   dotaznik aj ciel a pripomienky zapni podla potreby.

Kopia `DrinkWaterRecovery` nie je zaloha na automaticky import a nema limit
4 MiB urceny prenosnej zalohe. Zachovava podklady na pripadnu rucnu zachranu;
bez platnej zalohy nevieme slubit opravu alebo dopocitanie stratenych udajov.
Ak nie je dostupne ani citanie uloziska alebo zapis suboru, export moze zlyhat.
Pri chybe zapisu sa nehlasi uspech; trvale ulozenie pri chybe disku a spravanie
skutocneho `SharedPreferences.Commit` treba overit na zariadeni.

Regresne kontroly v `DataChecks` pouzivaju produkcny `AppStateStore` s testovacim
uloziskom v pamati. Overuju 500 + 250 ml pri zmene rezimu zo starej obrazovky,
subezne zapisy, opakovany token, poskodeny JSON a `null` kolekcie, zachovanie
povodnych retazcov, potvrdenie obnovy a nahradenie poskodeneho zoznamu.
Neoveruju Android UI, skutocne zlyhanie disku ani vyber suboru.

Na testovacej instalacii este over: zapis vody z notifikacie a naslednu zmenu
rezimu bez straty davky, obrazovku obnovy so synteticky poskodenym stavom,
zrusenie potvrdenia, citatelnost exportovanej kopie a obnovu platnej zalohy.

## Pristupnost a rucne overenie

Polia maju trvale popisy spojene s ovladacim prvkom. Vysky tlacidiel a poli
sa prisposobuju textu s minimalnym cielom 48 dp. Pri vacsom pisme alebo
uzkom displeji sa horne karty zoradia pod seba. Dalsia pripomienka ma vlastny
riadok cez celu sirku. V podrobnych prehladoch otvor
"Zobrazit hodnoty grafu: 7 dni" alebo "30 dni" pre textove riadky datum,
zaznamenany objem a ciel. Tmave/svetle stlpce nie su jedinym zdrojom udajov.

Pri uprave navigacie 16.11.2026 sa lokalne overili styri sekcie na emulatore
Android 15 (API 35), pevna lista pri posuvani, prepinanie s otvorenou klavesnicou,
obnova vybranej sekcie pri zmene zobrazenia a sirka 320 dp s pismom 200 %.
Karta dalsej pripomienky zostala citatelna a velka navigacia sa rozlozila do dvoch
riadkov. Emulator bol vrateny na povodnu hustotu a pismo. Tato kontrola nezahrna
TalkBack, vsetky dialogy, skutocny telefon ani dorucovanie alarmov.

Na telefone alebo emulatore treba este prejst tieto akceptacne kroky:

1. Zapni TalkBack. Prejdi vyplnene polia, vybery, zapis vody a tlacidla
   upravy/odstranenia roznych pripomienok. Over nazov, hodnotu a poradie fokusu.
2. Zvacsi systemove pismo a velkost zobrazenia. Over citatelnost suctov,
   popisov, dialogov a tlacidiel, posuvanie stranky a dostupnost klavesnice.
3. Zadaj obrateny casovy rozsah, oprav chybu pri poli a uloz plan. Skontroluj,
   ze povodna historia zostala zachovana. Pri 101. pripomienke ma chybu citat
   aj citacka a editor sa nesmie zavriet.
4. Otvor prehlady a oba textove zoznamy grafov, hodnoty porovnaj so zaznamami.
   Dekorativne grafy sa nemaju citat ako nepomenovane ovladacie prvky.
5. Over zamietnutie aj obnovenie povoleni, vypnuty kanal, zamknuty telefon,
   usporny rezim, restart, zmenu casu a systemovy vyber suborov pri zalohe.

Automaticke kontroly overuju datovu logiku, XML popisy a rastuce vysky;
nie su skuskou TalkBack ani potvrdenim vizualnej kvality na zariadeni.
