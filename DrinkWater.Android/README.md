# DrinkWater Ritual Android

Natívna aplikácia pre Android vytvorená v .NET for Android (`net10.0-android`).
Pri prvom spustení sa otvorí v angličtine aj na telefóne nastavenom na slovenčinu.
Ťuknutím na **SK** vpravo hore prepneš aplikáciu do slovenčiny. Tlačidlom **EN**
sa vrátiš k angličtine. Aplikácia si voľbu zapamätá aj po zatvorení.
Návod nižšie používa slovenské názvy ovládacích prvkov.

<a id="co-vie"></a>

## Čo aplikácia ponúka

- Denný cieľ príjmu vody, priebežné plnenie cieľa a rýchly zápis 150, 250, 330 alebo 500 ml.
- Manuálny plán aj voliteľný odhad cieľa z dotazníka s rozpisom použitých faktorov.
- Zachovanie uloženého cieľa pri označení obmedzenia tekutín, ochorenia obličiek alebo srdca.
- Ilustračný profil dóš (váta, pitta, kapha). Profil neovplyvňuje objem cieľa.
- Históriu pitia podľa dní a štatistiky za 7 a 30 dní vrátane priemeru, aktívnych dní, splnených cieľov a pravidelnosti zapisovania.
- Miestne uloženie nastavení a plánovanie upozornení cez `AlarmManager`.

<a id="prve-pouzitie"></a>

## Prvé použitie

Spodná lišta prepína štyri stránky. **Dnes** zobrazuje zapísané množstvo, cieľ,
ďalšiu pripomienku a tlačidlá na zápis. **História** obsahuje štatistiky a podrobné
prehľady. **Profil** obsahuje voliteľný dotazník a výsledok výpočtu. Vo **Viac**
nájdeš manuálny plán, upozornenia, vlastné pripomienky, zálohy, návod a odkaz
na systémové nastavenia upozornení.

Lišta zostáva dostupná pri posúvaní. Pri prepínaní medzi stránkami zostávajú
rozpracované polia dotazníka vyplnené. Uložíš ich spustením výpočtu.
Nová sekcia sa otvorí od začiatku. Po obnovení aktivity sa zachová vybraná
sekcia. Pri veľkom písme na úzkom telefóne sa navigácia rozloží do dvoch riadkov.

1. Otvor **Viac → Manuálny plán**, zadaj svoj denný cieľ a stlač **Uložiť manuálny plán**. Rozsah 500 až 5000 ml je technický limit vstupu. Vhodnosť množstva pre tvoje zdravie aplikácia neposudzuje.
2. Na stránke **Dnes** zapíš vodu napríklad tlačidlom **+250 ml**. Dnešný súčet a percento cieľa sa hneď aktualizujú. Na zápis nepotrebuješ povolené upozornenia. **Vymazať dnešné záznamy** po potvrdení odstráni všetky dnešné dávky aj ich časy.
3. Vo **Viac → Upozornenia** vyber režim, vyplň zobrazené časy a stlač **Uložiť nastavenia pripomienok**. Ak Android požiada o povolenie, rozhodni sa v systémovom dialógu. Aj po zamietnutí môžeš zapisovať vodu. Ďalší termín uvidíš na stránke **Dnes**. Približné alarmy môžu meškať.
4. Vo **Viac → Moje pripomienky** môžeš vytvoriť samostatnú pripomienku s vlastným názvom, poznámkou, časmi a dňami. Jej upozornenie nezapisuje vodu ani nepotvrdzuje užitie lieku. **História → Podrobné prehľady a grafy** zobrazujú zaznamenané množstvá. Deň bez záznamu nehovorí, koľko vody si vypil.
5. Pred vymazaním údajov alebo výmenou telefónu otvor **Viac → Export a záloha histórie → Uložiť zálohu JSON**. CSV slúži na prezeranie histórie. Na obnovu aplikácia potrebuje JSON.

<a id="navod-priamo-v-aplikacii"></a>

### Návod priamo v aplikácii

Vo **Viac** otvor **Návod na používanie**. Šesť rozbaľovacích tém pokrýva prvé
kroky, denný zápis a históriu, profil, pripomienky, zálohu a riešenie problémov.
Ťuknutím na názov tému rozbalíš alebo zbalíš. Späť sa vrátiš systémovým tlačidlom
alebo tlačidlom na konci návodu. Pri otočení obrazovky zostanú otvorené témy
rozbalené. Návod funguje offline a jeho čítanie nemení údaje ani nastavenia.
Opisuje natívnu aplikáciu. Webová verzia má vlastné údaje aj výber jazyka.

Plánovanie opisujú [pravidlá pripomienok](REMINDERS.md). Ukladanie údajov
a priebeh systémových udalostí opisuje [architektúra](../docs/ARCHITECTURE.md).

## Build

Projekt používa SDK 10.0.403 pripnuté v koreňovom `global.json`, Android workload
36.1.118 a JDK 21.0.8. Na Jánovom počítači poskytuje vývojové nástroje Visual
Studio 2026. Bežný build spusti z adresára `DrinkWater.Android`.

```powershell
dotnet build DrinkWater.Android.csproj -f net10.0-android --no-incremental -warnaserror
```

## APK

Cesta k Debug APK po zostavení je
`bin/Debug/net10.0-android/com.companyname.DrinkWater.Android-Signed.apk`.
Debug APK obsahujúce aj potrebné zostavy vytvoríš príkazom

```powershell
dotnet build DrinkWater.Android.csproj -t:SignAndroidPackage --no-incremental -warnaserror -p:EmbedAssembliesIntoApk=true
```

Tým vznikne lokálny balík. Inštalácia do telefónu alebo emulátora, podpis
vydania a distribúcia sú samostatné kroky. Pokyny k SDK, obnoveniu workloadov
na čistom počítači a kontrolám CI obsahuje [koreňový návod](../README.md#toolchain-and-ci).
Zostavenie vyžaduje nulový počet varovaní. Dve lokálne výnimky `CA1422`
pokrývajú staršie rozhranie upozornení pre Android 7. Funkčnosť na zariadení
treba overiť samostatne.

Pri aktualizácii cez `adb install -r` musí nový APK používať rovnaký podpis
ako nainštalovaná verzia. Vývojové prostredia môžu používať rôzne kľúče.
Pri chybe `INSTALL_FAILED_UPDATE_INCOMPATIBLE` použi pôvodný vývojový kľúč.
Odinštalovaním môžeš prísť o históriu. Podpisové kľúče nepatria do repozitára.

### Inštalácia testovacej verzie

Pri priamom stiahnutí APK môže prehliadač alebo Android zobraziť upozornenie
aj pri podpísanom vydaní. Ponechaj službu Play Protect zapnutú. Ak označí
aplikáciu za škodlivú, inštaláciu zastav a pošli vydavateľovi presné hlásenie.
Pri zákaze správcu požiadaj o schválenie aplikácie pre daný telefón alebo
pracovný profil. [Google Play Protect](https://support.google.com/googleplay/answer/2812853?hl=sk)

Pri prechode z Debug na Release vytvor najprv vo **Viac → Export a záloha histórie**
zálohu JSON. Android vyžaduje pri aktualizácii rovnaký podpis. Pri odlišnom
podpise bude potrebné po zálohovaní odinštalovať Debug, nainštalovať Release,
obnoviť zálohu a znova zapnúť pripomienky. Rozsah zálohy je opísaný
v [návode k zálohovaniu](#sukromie-a-systemove-zalohovanie).

Pre vydavateľa aplikácie platí nasledujúci postup. Z adresára `DrinkWater.Android`
zostav Release APK. Použi JDK a Android SDK Build Tools z časti o zostavení.
Príkazy počítajú s nástrojmi na `PATH` a s existujúcim podpisovým kľúčom
v súbore určenom premennou `DRINKWATER_KEYSTORE`. Heslo zadáš do výzvy podpisovača.

```powershell
dotnet build DrinkWater.Android.csproj -c Release -t:Package -warnaserror
$output = 'bin/Release/net10.0-android'
zipalign -P 16 -f 4 "$output/com.companyname.DrinkWater.Android.apk" "$output/DrinkWater-aligned.apk"
apksigner sign --ks $env:DRINKWATER_KEYSTORE --ks-key-alias drinkwater-release --out "$output/DrinkWater-Release.apk" "$output/DrinkWater-aligned.apk"
apksigner verify --verbose --print-certs "$output/DrinkWater-Release.apk"
Get-FileHash "$output/DrinkWater-Release.apk" -Algorithm SHA256
```

Distribuuj overený `DrinkWater-Release.apk` spolu s jeho SHA-256. Podpisovací
kľúč aj jeho heslo bezpečne zálohuj mimo projektu pre ďalšie aktualizácie.
Pre vydanie v Google Play sa zostavuje Release AAB pridaním
`-p:AndroidPackageFormats=aab` do príkazu na zostavenie. Pred nahratím podpíš
balík nahrávacím kľúčom pre danú aplikáciu. Pozvaní testeri potom inštalujú cez
Obchod Play. [Podpisovanie vydaní](https://developer.android.com/studio/publish/app-signing)
· [Interné testovanie](https://support.google.com/googleplay/android-developer/answer/9845334?hl=sk)

Pri prvom nastavení **Play App Signing** vyber import existujúceho podpisovacieho
kľúča aplikácie a použi šifrovaný prenos podľa pokynov konzoly. Vyber kľúč
`drinkwater-release`, ktorým je podpísané APK z GitHubu. Tým umožníš aktualizácie
medzi týmito distribúciami bez odinštalovania. AAB je podpísaný samostatným
nahrávacím kľúčom `drinkwater-upload`. Pred sprístupnením porovnaj SHA-256
odtlačok podpisového certifikátu aplikácie v konzole s odtlačkom pri vydaní
na GitHube. [Správa kľúčov v Google Play](https://support.google.com/googleplay/android-developer/answer/9842756?hl=sk)

<a id="denny-zaznam-a-manualny-rezim"></a>

## Denný záznam a manuálny plán

Zápis vody patrí miestnemu kalendárnemu dňu v telefóne. Prvý zápis, uloženie
plánu alebo obnovenie obrazovky po polnoci začne nový deň s nulovým súčtom.
Ak sa po zmene hodín alebo časového pásma vrátiš na evidovaný dátum, aplikácia
použije jeho uložený súčet a dávky. Uloženie nového plánu zmení cieľ aktuálneho
dňa. Vymazanie dnešných záznamov odstráni jeho súčet a dávky. Ostatné dni si
zachovajú pôvodné dátumy, ciele a zápisy.

Pred uložením režimu pripomienok, manuálneho plánu, dotazníka aj pred obnovením
obrazovky aplikácia načíta aktuálny stav. Zmeny sa v procese vykonávajú a ukladajú
postupne. Dávka pridaná z upozornenia sa teda nestratí uložením staršieho obsahu
obrazovky. Zápis 250 ml z upozornenia a spotrebovanie jeho jednorazového tokenu
sa uložia spolu. Opakovaním rovnakej akcie ďalšia dávka nepribudne. Systém
alarmov a upozornení pracuje samostatne.

História uchováva najviac 120 denných záznamov vrátane aktuálneho dňa a 119
ďalších najnovších dátumov. Záznamy, ktoré sú po posune hodín v budúcnosti,
sa do aktuálnych štatistík nezapočítajú.

Manuálny cieľ musí byť od 500 do 5000 ml a počet pripomienok od 1 do 16. Začiatok
a koniec zadaj v tvare HH:mm od 00:00 do 23:59. Koniec musí nasledovať po začiatku
v ten istý deň. Rozsah cez polnoc aplikácia nepodporuje. Chybný vstup označí
pri poli a ponechá uložený plán aj históriu.

<a id="orientacny-odhad-a-zdravotne-obmedzenia"></a>

## Orientačný odhad a zdravotné obmedzenia

Tlačidlo **Vypočítať a použiť odhad** bez označených zdravotných obmedzení
prepíše cieľ a denný plán podľa pravidiel aplikácie. Koeficienty modelu nemajú
klinické overenie. Výsledok nepotvrdzuje zdravotnú potrebu tekutín ani vhodnosť
cieľa. Percentuálne zastúpenie živlov je ilustračné.

Pri označení aspoň jednej z možností **Lekár mi odporučil obmedziť príjem tekutín**,
**Ochorenie obličiek** alebo **Ochorenie srdca alebo opuchy** výpočet ponechá
uložený cieľ, počet pripomienok a časový rozsah. Vysvetlí, že uložená hodnota
môže pochádzať z predvoleného nastavenia alebo skoršieho odhadu. Uložená hodnota
tým nezískava platnosť nového odporúčania. Hranica 2500 ml sa pri týchto
obmedzeniach už nepoužíva ako automatický strop.

V manuálnom pláne môžeš zadať hodnotu dohodnutú s lekárom. Hodnotu mimo
technického rozsahu 500 až 5000 ml nenahrádzaj najbližšou hranicou. Označené
políčka sa uložia pri stlačení tlačidla výpočtu. Po zrušení všetkých troch
označení sa pri ďalšom vyžiadanom výpočte opäť použije odhad. Označenie
obmedzenia ponechá pripomienky v aktuálnom režime. Ten môžeš zmeniť v časti
**Upozornenia**.

Výsledok uložený v známom predchádzajúcom formáte textov (verzia 1) sa dá
zobraziť v oboch jazykoch. Prepnutie jazyka nepotrebuje nový výpočet. Ak verzia
textov chýba alebo ju aplikácia nepodporuje, pri načítaní odstráni odvodené
čísla, texty a profil živlov. Zobrazí **Bez odhadu** a vysvetlí dôvod. Denný
cieľ, časový plán, dotazník, história a údaje naplánovaných pripomienok zostanú
zachované. Nový výpočet môžeš spustiť v časti **Profil**.

Úprava odvodených údajov pri načítaní sa najskôr vykoná v pamäti. Až ďalšou
bežnou operáciou sa uloží spolu s ostatným stavom. Kópia pôvodných údajov tak
pri samotnom čítaní stále obsahuje skutočné uložené reťazce. Vyžiadaný nový
výpočet uloží aktuálny formát. Tieto pravidlá platia pre natívnu aplikáciu.
PWA má samostatný dotazník aj údaje.

`DataChecks` overuje každé zdravotné obmedzenie i ich kombinácie, zachovanie
cieľov 500, 1000, 2500 a 5000 ml, časového plánu a histórie, opakovaný výpočet
po načítaní aj výpočet bez označených obmedzení. Kontroly úložiska zahŕňajú
chýbajúce a neznáme verzie textov, zachovanie ostatného stavu, opakované
načítanie a zachovanie nového výsledku. Na telefóne nastav manuálny cieľ 1000 ml
a vyskúšaj výpočet samostatne s každým z troch obmedzení. Over vysvetlenie aj
hodnotu 1000 ml pri výpočte a po opätovnom otvorení.

<a id="rychly-zapis-z-upozornenia"></a>

## Rýchly zápis z upozornenia

Rozbaľ upozornenie a stlač **Zapísať 250 ml**. Akcia uloží objem s aktuálnym
časom, zavrie upozornenie a preplánuje ďalšiu kontrolu. Ťuknutím na telo
upozornenia otvoríš aplikáciu. Z toho istého upozornenia môžeš zapísať jednu
dávku. Akcie z nahradených upozornení sa ignorujú.

1. Povoľ upozornenia a zapni pripomienky v dennom časovom rozsahu.
2. Po doručení stlač **Zapísať 250 ml** bez otvorenia aplikácie.
3. Otvor aplikáciu a over nárast o 250 ml aj záznam v histórii.
4. Po dosiahnutí cieľa over, že ďalšia kontrola pripadá na nasledujúci deň.

Alarmy sú približné. Úsporný režim Androidu môže doručenie oddialiť.

## Moje pripomienky

Vo **Viac → Moje pripomienky** môžeš vytvoriť pripomienku s názvom, voliteľnou
poznámkou, vybranými dňami týždňa a 1 až 16 rôznymi časmi v tvare HH:mm
oddelenými čiarkami. Pripomienku môžeš upraviť, vypnúť alebo odstrániť. Zoznam
má limit 100 položiek. Pri pokuse o uloženie 101. položky zostane editor otvorený
s chybou. Existujúcu položku môžeš upraviť aj pri plnom zozname. Vlastné pripomienky
fungujú nezávisle od denného cieľa a režimu pitných pripomienok. Upozornenie otvorí
zoznam. Nezapisuje vodu ani potvrdenie užitia lieku.

Aj tieto alarmy sú približné. Obnovujú sa po reštarte, aktualizácii a zmene času.
Oneskorená pripomienka z predošlého dňa sa nezobrazí. Neexistujúci čas pri jarnom
posune hodín sa presunie na prvú platnú minútu. Pri jesennom opakovaní hodiny
sa použije neskorší výskyt, v Bratislave štandardný čas. Aplikácia porovnáva
aj okamihy UTC, aby pri otvorení medzi oboma výskytmi zostal naplánovaný jeden termín.

Importovaná záloha musí obsahovať identifikátor formátu, verziu a históriu.
Verzia 2 vyžaduje aj zoznam vlastných pripomienok s ich poznámkami. Pri chýbajúcom
poli sa import zastaví pred potvrdením. Obnova nahradí históriu aj vlastné
pripomienky a všetky pripomienky vypne. Záloha verzie 1 neobsahuje vlastné
pripomienky, takže jej obnovením sa ich zoznam vymaže. CSV obsahuje iba históriu pitia.

<a id="sukromie-a-systemove-zalohovanie"></a>

## Súkromie a systémové zálohovanie

Android aplikácia používa ručné zálohy. `allowBackup=false` vypína systémové
cloudové zálohovanie. `backup_rules.xml` pre Android 7 až 11 a
`data_extraction_rules.xml` pre Android 12 a novší navyše vylučujú všetky
dátové oblasti aplikácie z cloudovej zálohy a prenosu medzi zariadeniami. Týka
sa to dotazníka, histórie, vlastných pripomienok aj dočasných tokenov a termínov
alarmov. Samotné `allowBackup=false` nemusí pri niektorých zariadeniach blokovať
prenos medzi telefónmi. [Android Auto Backup](https://developer.android.com/identity/data/autobackup)

Pred odinštalovaním, vymazaním údajov či výmenou telefónu vytvor JSON zálohu
a over jej čitateľnosť. Obnova stratenej histórie závisí od tvojej ručnej zálohy.
Skoršie kópie vytvorené systémom alebo používateľom sa spravujú v príslušnom
úložisku. Aktualizácia ich nevymaže. Pravidlá zálohovania neurčujú šifrovanie
miestnych údajov ani exportov. Správanie systémovej zálohy a prenosu treba
overiť na konkrétnom zariadení a verzii Androidu.

**JSON** obsahuje dennú históriu, cieľ, frekvenciu pripomienok, denné časové
rozpätie, večerný čas a vlastné pripomienky s poznámkami. Meno, dátum narodenia,
zdravotné odpovede, odhad, jazyk rozhrania, povolenia, tokeny a termíny alarmov
sa doň neukladajú. Názvy a poznámky ostávajú v jazyku, v ktorom si ich napísal,
a môžu obsahovať citlivé údaje. Oba exporty sú čitateľné bez hesla. Vybrané
úložisko ich môže nezávisle od systémovej zálohy synchronizovať do cloudu.

**CSV** obsahuje denné súčty a jednotlivé zápisy. V oboch jazykoch má rovnakú
hlavičku `typ;datum;cas;objem_ml;ciel_ml`, typy riadkov `den` a `davka`
a pôvodný formát dátumov a časov. Existujúce importy do tabuliek tak môžu
používať rovnaké stĺpce. Na obnovenie údajov v aplikácii slúži JSON.

Obnova ponechá platný miestny zdravotný dotazník cieľového telefónu aj miestnu
voľbu jazyka. Na novej inštalácii má dotazník predvolené odpovede. Po obnove
ho skontroluj. Pripomienky sa vypnú. Predchádzajúce jednorazové tokeny a mapy
termínov sa odstránia a nové termíny vzniknú až po opätovnom zapnutí. Pri zrušení
obnovy alebo odmietnutí súboru zostanú história a pripomienky zachované.

Export aj import JSON kontrolujú pravidlá manuálneho plánu a zhodu súčtov
histórie. Pri poškodenom miestnom stave vrátane neplatného časového rozsahu
sa bežné zapisovanie pozastaví. Postupuj podľa návodu na obnovu nižšie. Import
ponechá pôvodné dátumy aj po posune hodín dozadu. Ak súčet dávok prevyšuje denný
súčet, aplikácia zálohu odmietne. Poškodené súčty sa automaticky nedopočítavajú.

1. Vo **Viac → Export a záloha histórie** stlač **Uložiť zálohu JSON** a vyber umiestnenie.
2. Pri obnove stlač **Obnoviť zálohu**, vyber súbor, skontroluj jeho prehľad a potvrď nahradenie. Po obnove znova zapni požadované pripomienky.
3. Pre import aj export JSON platí limit 4 MiB (4 194 304 bajtov vrátane prípadnej značky UTF-8 BOM). Nadlimitný export sa odmietne pred zápisom obsahu. Systémový výber umiestnenia už mohol vytvoriť prázdny súbor. Taký súbor sa nedá obnoviť. Pri veľkej histórii môžeš použiť CSV export na prezeranie.

Na telefóne over výber súboru, uloženie aj obnovu. Pri overovaní pripomienok
a záloh vyskúšaj aj tieto situácie.

1. Nastav rannú a večernú pripomienku, vyber dni a vytvor dve pripomienky v rovnakom čase.
2. Vypni pitné pripomienky a over doručenie vlastných pripomienok.
3. Vyskúšaj úpravu, vypnutie a odstránenie pred doručením aj po ňom.
4. Over zamknutý telefón, úsporný režim, reštart a zmenu časového pásma.
5. Zakáž a znova povoľ upozornenia. Otvor aplikáciu a over obnovenie plánu.
6. Obnov zálohu verzie 1 aj 2. Skontroluj nahradenie údajov a vypnutie pripomienok.
7. Pri dennej kontrole over zachovanie termínu po opakovanom otvorení, odklad po zápise vody a oneskorené doručenie v rámci denného rozsahu.
8. Pri 100 vlastných pripomienkach vyskúšaj pridanie 101. položky, zobrazenie chyby v editore, úpravu existujúcej položky a pridanie po odstránení jednej pripomienky.

Z adresára `DrinkWater.Android` spusti logické kontroly pripomienok a dátové
kontroly dňa, manuálneho plánu a záloh.

```powershell
dotnet run --project ../verification/ReminderChecks/ReminderChecks.csproj
dotnet run --project ../verification/DataChecks/DataChecks.csproj
```

Testy používajú pevné časy a syntetické údaje bez zmeny hodín telefónu.
Kontrolujú vylúčenia v oboch formátoch systémového zálohovania, obsah ručnej
zálohy, obnovu v1/v2, zrušenie prípravy bez zmeny pôvodných údajov, neplatné
súbory a spoločný veľkostný limit. Po zostavení Android aplikácie môžeš
z koreňa repozitára overiť aj výsledný manifest.

```powershell
dotnet run --project verification/DataChecks/DataChecks.csproj -- --manifest DrinkWater.Android/obj/Debug/net10.0-android/android/AndroidManifest.xml
```

Kontrola číta konfiguráciu a spúšťa dátové modely. Systémové zálohovanie
a výber súborov na zariadení treba vyskúšať osobitne.

<a id="ked-nieco-nefunguje"></a>

## Keď niečo nefunguje

| Situácia | Postup |
| --- | --- |
| Upozornenie neprišlo | Over režim, denný rozsah, splnenie cieľa a povolenie. Otvor **Nastavenia upozornení v telefóne** a skontroluj kanály pitných aj vlastných pripomienok. Android môže upozornenie oneskoriť. |
| Neplatný manuálny plán | Oprav označené pole. Časy zadaj v tvare HH:mm. Koniec musí nasledovať po začiatku v ten istý deň. Znova ulož plán. |
| 101. vlastná pripomienka | Uprav existujúcu položku alebo uvoľni miesto odstránením jednej pripomienky. Pri odmietnutí pridania zostane editor otvorený a zobrazí chybu. |
| Záloha sa nedá načítať | Over formát DrinkWater JSON, verziu 1 alebo 2 a limit 4 MiB. Kontrola súboru nenahradí údaje a neopraví nezrovnalosti v súčtoch. |
| Po obnove neprichádzajú pripomienky | Po obnove treba znova zapnúť pitné aj vlastné pripomienky. Skontroluj aj miestny dotazník, ktorý sa zo zálohy neprenáša. |
| Po zmene dátumu sa líši súčet | Aplikácia použije miestny dátum a jeho uložený záznam, ak ešte patrí medzi 120 dní v histórii. Pôvodný dátum udalosti spätne neposúva. |

<a id="ked-je-ulozisko-poskodene"></a>

## Keď je úložisko poškodené

Iba chýbajúci kľúč stavu označuje prvé spustenie. Prázdny, neplatný alebo
nekonzistentný uložený JSON aplikácia automaticky nenahradí predvolenými údajmi.
Hlavná obrazovka a podrobné prehľady zobrazia **Údaje nie sú dostupné**. Zápis
sa pozastaví a príjemca upozornení nezapíše dávku ani nevytvorí náhradnú históriu.
Príčinou môže byť aj chyba čítania alebo zápisu. Údaje aplikácie zatiaľ nemaž.

1. Najprv otvor **Export a obnova údajov → Uložiť kópiu pôvodných údajov (citlivé)**. Rovnaká možnosť je aj na bežnej obrazovke záloh. Formát `DrinkWaterRecovery` obsahuje pôvodné reťazce `AppStateJson` a `CustomRemindersJson` vrátane poškodeného obsahu. Môže obsahovať meno, dátum narodenia aj zdravotné odpovede. Súbor nie je šifrovaný a jeho poskytovateľ ho môže synchronizovať. Nepublikuj ho ani ho neposielaj ako bežný príklad.
2. Ak máš platnú zálohu `DrinkWater` v1/v2, stlač **Obnoviť zálohu**. Pred potvrdením sa pri nečitateľnom miestnom dotazníku zobrazí upozornenie, že sa použijú predvolené odpovede. Obnova funguje aj pri poškodenom pôvodnom zozname vlastných pripomienok. Zrušenie potvrdenia ponechá pôvodné údaje.
3. Potvrdením sa história aj vlastné pripomienky nahradia spolu a pripomienky zostanú vypnuté. Vráť sa a stlač **Skúsiť načítať znova**. Skontroluj históriu, dotazník aj cieľ a podľa potreby zapni pripomienky.

Kópia `DrinkWaterRecovery` slúži na prípadnú ručnú záchranu. Aplikácia ju
neimportuje ako zálohu. Nevzťahuje sa na ňu limit 4 MiB prenosnej zálohy.
Bez platnej zálohy nemožno zaručiť opravu ani dopočítanie stratených údajov.
Pri chybe čítania úložiska alebo zápisu súboru môže zlyhať aj vytvorenie kópie.
Aplikácia chybu zápisu neohlási ako úspech. Trvácnosť údajov pri chybe disku
a správanie rozhrania `SharedPreferences.Commit` treba overiť na zariadení.

Regresné kontroly `DataChecks` používajú produkčný `AppStateStore` s testovacím
úložiskom v pamäti. Overujú 500 + 250 ml pri zmene režimu zo staršej obrazovky,
súbežné zápisy, opakovanú akciu s rovnakým tokenom, poškodený JSON, kolekcie
s hodnotou `null`, zachovanie pôvodných reťazcov, potvrdenie obnovy a nahradenie
poškodeného zoznamu. Na testovacej inštalácii vyskúšaj zápis z upozornenia
a následnú zmenu režimu, obrazovku obnovy so synteticky poškodeným stavom,
zrušenie potvrdenia, čitateľnosť exportovanej kópie aj obnovu z platnej zálohy.
Obsluha obrazoviek, výber súboru a skutočná chyba disku sú samostatné skúšky.

<a id="pristupnost-a-rucne-overenie"></a>

## Prístupnosť a ručné overenie

Polia majú trvalé popisy prepojené s ovládacími prvkami. Výška polí a tlačidiel
sa prispôsobuje veľkosti písma. Minimálna dotyková plocha má výšku 48 dp.
Pri väčšom písme alebo úzkom displeji sa horné karty zoradia pod seba.
Ďalšia pripomienka má samostatný riadok cez celú šírku. V podrobných prehľadoch
otvor **Zobraziť hodnoty grafu (7 dní)** alebo **Zobraziť hodnoty grafu (30 dní)**.
Pri každom riadku uvidíš dátum, zaznamenaný objem a cieľ aj bez rozlišovania
tmavých a svetlých stĺpcov.

Pri úprave navigácie 16. 11. 2026 sa na emulátore s Androidom 15 (API 35)
overili štyri sekcie, pevná lišta pri posúvaní, prepínanie s otvorenou klávesnicou,
obnova vybranej sekcie a šírka 320 dp pri zväčšení písma na 200 %. Karta ďalšej
pripomienky zostala čitateľná a navigácia sa rozložila do dvoch riadkov. Hustota
aj písmo emulátora sa vrátili na pôvodné nastavenie. Táto historická kontrola
nepokrýva TalkBack, všetky dialógy, doručovanie alarmov ani fyzický telefón.

Pri overovaní aktuálnej aplikácie na emulátore alebo telefóne postupuj takto.

1. Zapni TalkBack. Prejdi prepínač **SK / EN**, vyplnené polia, výbery, zápis vody a tlačidlá úpravy aj odstránenia pripomienok. Over názov, hodnotu, označenie jazyka a poradie fokusu.
2. Zväčši systémové písmo a veľkosť zobrazenia. Over čitateľnosť súčtov, popisov, dialógov a tlačidiel, posúvanie stránky aj dostupnosť klávesnice.
3. Zadaj obrátený časový rozsah, oprav označenú chybu a ulož plán. Over zachovanie histórie. Pri pokuse o 101. pripomienku má chybu prečítať aj čítačka a editor má zostať otvorený.
4. Otvor oba textové zoznamy grafov a porovnaj ich s dennými záznamami. Dekoratívne grafy sa nemajú čítať ako nepomenované ovládacie prvky.
5. Vyskúšaj zamietnutie aj obnovenie povolenia, vypnutý kanál, zamknutý telefón, úsporný režim, reštart, zmenu času a systémový výber súboru pri zálohe.

Automatické kontroly pokrývajú dátovú logiku, XML popisy a prispôsobenie výšky.
TalkBack a vizuálnu kvalitu overuj aj priamo na zariadení.
