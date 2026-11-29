<a id="nastavenie-upozorneni"></a>

# Nastavenie upozornení

Pri prvom spustení je aplikácia v angličtine. Ak chceš postupovať podľa
slovenských názvov, vpravo hore na hlavnej obrazovke stlač **SK**. Vo **Viac →
Upozornenia** vyber režim a stlač **Uložiť nastavenia pripomienok**.

Začiatok a koniec denného rozsahu zadaj v tvare HH:mm od 00:00 do 23:59.
Koniec musí nasledovať po začiatku v ten istý deň. Rozsah cez polnoc aplikácia
nepodporuje. Pri uložení manuálneho plánu sa kontroluje aj cieľ od 500 do 5000 ml
a počet od 1 do 16 pripomienok. Pri chybe oprav vstup a zopakuj uloženie.
Dovtedy zostanú v platnosti pôvodné nastavenia aj história.

- **Pri každom pohári** nastav začiatok, koniec a počet pripomienok od 1 do 16. Dĺžka denného rozsahu vydelená týmto počtom určuje interval. Najkratší interval je 45 minút. Skutočný počet doručených upozornení sa môže líšiť. Zápis vody odloží ďalšiu pripomienku. Platný termín zostáva rovnaký aj po otvorení aplikácie alebo návrate na hlavnú obrazovku.
- **Raz denne večer** nastav čas v tvare HH:mm. Predvolený čas je 20:00. Upozornenie ukáže dnešné množstvo a zvyšok do cieľa najviac raz za miestny kalendárny deň.
- **Vypnuté** zruší naplánované pitné pripomienky aj zobrazené pitné upozornenie. Vlastné pripomienky majú samostatné nastavenia.

Po dosiahnutí cieľa sa v daný deň ďalšie pitné upozornenia nezobrazia. Android
môže doručenie oddialiť. Večerné upozornenie oneskorené do ďalšieho dňa sa vynechá.

Pri rozsahu od 08:00 do 20:00 a počte 8 vychádza interval 90 minút.
Ak kontrola pripadá na 09:30, otvorenie aplikácie o 09:29 termín zachová.
Zápis vody o 09:29 ho posunie na 10:59, pokiaľ cieľ ešte nie je splnený.
Pri otvorení sa zachová aj oneskorený termín, ak patrí dnešku a denný rozsah
ešte trvá. Po doručení sa naplánuje ďalšia kontrola. Uloženie nového plánu,
vymazanie dnešných záznamov alebo zmena systémového času či pásma plán prepočíta.
Po reštarte sa platný uložený termín obnoví.

Uloženie alebo vypnutie režimu vychádza z najnovšieho uloženého stavu vrátane
dávok pridaných z upozornenia. Pri poškodenom alebo nedostupnom stave sa zápis
pozastaví bez uloženia predvolených údajov. [Návod na obnovu úložiska](README.md#ked-je-ulozisko-poskodene)

Vlastné pripomienky používajú miestny kalendár a konkrétny okamih UTC. Chýbajúci
čas pri jarnom posune hodín sa presunie na prvú platnú minútu. Pri jesennom
opakovaní hodiny sa zvolí neskorší výskyt, v Bratislave štandardný čas. Napríklad
25. 10. 2026 sa pre termín 02:30 použije 02:30 +01:00 aj vtedy, keď aplikáciu
otvoríš počas prvého výskytu hodiny o 02:50 +02:00. Pre rovnaký termín sa naplánuje
jedno upozornenie. Aj tieto alarmy sú približné.

Skoršie uložené nastavenia sa zachovajú. Zapnuté pitné pripomienky použijú
priebežný režim a vypnuté zostanú vypnuté. Záloha JSON obsahuje aj večerný čas.
Po obnovení zo zálohy sa pripomienky vždy vypnú. Jazyk rozhrania zostáva miestnou
voľbou cieľového telefónu. Vlastné názvy a poznámky sa obnovia v pôvodnom znení.

Kontroly večerného a priebežného plánu, vlastných pripomienok, prechodu medzi
letným a zimným časom aj limitu 100 položiek spusti z koreňa repozitára.
Systémové hodiny pri tom netreba meniť.

```powershell
dotnet build verification/ReminderChecks/ReminderChecks.csproj
dotnet verification/ReminderChecks/bin/Debug/net10.0/ReminderChecks.dll
```

Na telefóne over prepnutie všetkých troch režimov, uloženie po opätovnom otvorení
aplikácie, doručenie na pozadí, odklad po zápise vody, potlačenie pri splnenom
cieli, zmenu času, reštart telefónu aj zamietnuté povolenie. Po zmene jazyka
skontroluj nasledujúce pitné upozornenie aj jeho akciu **Zapísať 250 ml**.
