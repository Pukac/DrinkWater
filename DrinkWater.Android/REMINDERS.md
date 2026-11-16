# Nastavenie upozorneni

V casti Upozornenia vyber rezim a stlac Ulozit nastavenie upozorneni.

Zaciatok a koniec denneho rozsahu musia byt HH:mm (00:00 az 23:59),
koniec neskor ako zaciatok v rovnakom dni. Rozsah cez polnoc nie je podporovany.
Pri ukladani manualneho rezimu sa kontroluje aj ciel 500 az 5000 ml a
pocet 1 az 16 pripomienok. Pri chybe zostanu ulozene nastavenia aj historia
nezmenene; oprav vstup a ulozenie zopakuj.

- Pripominat kazdy pohar: nastav zaciatok, koniec a frekvenciu (1 az 16). Interval je dlzka denneho rozsahu delena touto hodnotou, najmenej 45 minut. Nie je to zaruceny pocet dorucenych upozorneni. Zapis vody odlozi dalsiu pripomienku; otvorenie appky alebo navrat na hlavnu obrazovku platny termin neposuva.
- Raz denne vecer: nastav cas HH:mm, predvolene 20:00. Upozornenie ukaze dnesne mnozstvo a zvysok do ciela; najviac raz za miestny kalendarny den.
- Vypnute: zrusi naplanovane pripomienky aj zobrazene upozornenie.

Pri splnenom cieli sa dalsie upozornenia v ten den nezobrazuju. Android moze dorucenie odlozit. Vecerne upozornenie oneskorene do dalsieho dna sa nezobrazi.

Priklad: pri rozsahu 08:00 az 20:00 a frekvencii 8 je interval 90 minut.
Ak je kontrola naplanovana na 09:30, otvorenie o 09:29 ju ponecha na 09:30.
Zapis vody o 09:29 ju posunie na 10:59, pokial ciel este nie je splneny.
Aj oneskoreny termin sa pri otvoreni zachova, ak patri dnesku a denny
rozsah este neskoncil. Po doruceni sa naplanuje dalsia kontrola.
Ulozenie noveho planu, vymazanie dneska a zmena systemoveho casu alebo
pasma plan prepocitaju. Po restarte sa platny ulozeny termin obnovi.

Ulozenie alebo vypnutie rezimu pouzije najnovsi ulozeny stav, vratane davok
pridanych z notifikacie. Pri poskodenom alebo nedostupnom stave sa vodne
operacie pozastavia bez zapisu predvolenych udajov. Postup je v
[navode na obnovu uloziska](README.md#ked-je-ulozisko-poskodene).

Vlastne pripomienky pouzivaju miestny kalendar a konkretny UTC okamih.
Neexistujuci jarny cas sa posunie na prvu platnu minutu; pri jesennom
opakovani hodiny sa zvoli neskorsi vyskyt (v Bratislave standardny cas).
Napriklad 25.10.2026 o 02:30 sa pouzije 02:30 +01:00, aj ked je appka
otvorena pocas prveho vyskytu 02:50 +02:00. Druhykrat za rovnaky termin
sa pripomienka neplanuje. Alarmy nadalej nie su presnym budikom.

Starsie ulozene nastavenia zostavaju zachovane: zapnute pripomienky pouzivaju priebezny rezim, vypnute zostavaju vypnute. JSON zaloha obsahuje aj vecerny cas; po obnove zostavaju pripomienky vypnute, ako doteraz.

Kontroly vecerneho a priebezneho planu, vlastnych pripomienok, DST a limitu 100 poloziek
(z korena repozitara, bez zmeny systemovych hodin):

    dotnet build verification/ReminderChecks/ReminderChecks.csproj
    dotnet verification/ReminderChecks/bin/Debug/net10.0/ReminderChecks.dll

Na telefone treba overit prepnutie vsetkych troch rezimov, ulozenie a opatovne otvorenie aplikacie, dorucenie na pozadi, odlozenie po zapise vody, potlacenie pri splnenom cieli, zmenu casu, restart telefonu a odmietnute povolenie upozorneni.
