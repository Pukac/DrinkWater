using Android.App;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace DrinkWater.Android;

[Activity(Label = "Návod na používanie", Exported = false, Theme = "@style/MainTheme")]
public class GuideActivity : Activity
{
    private static readonly (string Title, string Body)[] Chapters =
    [
        ("Začíname", "Vo Viac otvor Manuálny režim, zadaj vlastný denný cieľ a ulož ho. Rozsah 500 až 5000 ml je technická hranica aplikácie, nie zdravotné odporúčanie. Na stránke Dnes potom zapíš vypitú vodu napríklad tlačidlom +250 ml. Dotazník aj pripomienky sú voliteľné."),
        ("Dnes a história", "Na stránke Dnes vidíš zaznamenané množstvo, cieľ a ďalšiu pripomienku. Tlačidlá pridajú 150, 250, 330 alebo 500 ml. Vymazanie dnešných záznamov po potvrdení odstráni všetky dnešné dávky, nie iba poslednú. V Histórii nájdeš prehľady a grafy; chýbajúci záznam neznamená, že si nepil. Aplikácia uchováva najviac 120 dní."),
        ("Profil a odhad", "Dotazník v Profile je voliteľný. Tlačidlo na výpočet bez označeného obmedzenia použije odhad a prepíše cieľ aj denný plán. Model nie je klinicky overený. Ak označíš obmedzenie tekutín, ochorenie obličiek alebo srdca a spustíš výpočet, uložený cieľ a plán zostanú zachované. Samotné označenie sa uloží až po stlačení výpočtu. Pri obmedzení nastav cieľ dohodnutý s lekárom ručne; ak je mimo podporovaného rozsahu, aplikácia ho nepodporuje."),
        ("Pripomienky", "Vo Viac v časti Upozornenia vyber režim, vyplň potrebné časy a ulož nastavenie. Podľa verzie Androidu môžeš potrebovať aj povolenie upozornení. Po splnení cieľa sa pitné upozornenia nezobrazujú a systém ich môže oneskoriť. Moje pripomienky fungujú samostatne, aj keď sú pitné upozornenia vypnuté. Nepotvrdzujú užitie lieku ani nezapisujú vodu."),
        ("Záloha a obnova", "Vo Viac otvor Export a záloha histórie. JSON slúži na obnovu, CSV iba na prezeranie histórie. Systémové zálohovanie aplikácie je vypnuté, preto si pred odinštalovaním alebo výmenou telefónu ulož JSON. Súbory nie sú šifrované a vybrané úložisko ich môže synchronizovať. Obnova nahradí históriu, režim a vlastné pripomienky; platný miestny dotazník zostane. Pripomienky sa po obnove vypnú a treba ich znova zapnúť."),
        ("Keď niečo nefunguje", "Ak upozornenie neprišlo, skontroluj jeho režim, čas a povolenie aj kanály v nastaveniach telefónu. Neplatný cieľ alebo čas treba opraviť pred uložením. Pri poškodenom úložisku si najprv ulož kópiu pôvodných dát; obsahuje aj citlivé údaje, nie je šifrovaná a nie je bežnou zálohou na automatickú obnovu. Potom môžeš skúsiť platnú JSON zálohu. Obnova poškodených dát môže nahradiť aj miestny dotazník.")
    ];

    private bool[] _expanded = new bool[Chapters.Length];

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var saved = savedInstanceState?.GetBooleanArray("expanded_chapters");
        if (saved?.Length == Chapters.Length) _expanded = saved;

        var density = Resources!.DisplayMetrics!.Density;
        int Dp(int value) => (int)(value * density + 0.5f);
        var layout = new LinearLayout(this) { Orientation = Orientation.Vertical };
        layout.SetPadding(Dp(20), Dp(20), Dp(20), Dp(20));
        layout.AddView(new TextView(this) { Text = "Návod na používanie", TextSize = 26, Typeface = Typeface.DefaultBold });
        layout.AddView(new TextView(this) { Text = "Ťuknutím otvoríš alebo zatvoríš tému. Vrátiť sa môžeš tlačidlom Späť v telefóne.", TextSize = 16 });

        for (var i = 0; i < Chapters.Length; i++)
        {
            var index = i;
            var chapter = Chapters[index];
            var button = new Button(this);
            button.SetAllCaps(false);
            button.SetMinHeight(Dp(48));
            button.SetPadding(Dp(12), Dp(8), Dp(12), Dp(8));
            button.SetBackgroundResource(Resource.Drawable.btn_secondary);
            button.SetTextColor(Color.ParseColor("#173331"));
            var buttonLayout = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            buttonLayout.SetMargins(0, Dp(12), 0, 0);
            layout.AddView(button, buttonLayout);

            var body = new TextView(this) { Text = chapter.Body, TextSize = 16 };
            body.SetPadding(Dp(12), Dp(12), Dp(12), Dp(8));
            layout.AddView(body, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
            void UpdateChapter()
            {
                button.Text = $"{chapter.Title} – {(_expanded[index] ? "skryť" : "zobraziť")}";
                body.Visibility = _expanded[index] ? ViewStates.Visible : ViewStates.Gone;
            }
            button.Click += (_, _) => { _expanded[index] = !_expanded[index]; UpdateChapter(); };
            UpdateChapter();
        }

        var back = new Button(this) { Text = "Späť do nastavení" };
        back.SetAllCaps(false);
        back.SetMinHeight(Dp(48));
        back.Click += (_, _) => Finish();
        layout.AddView(back);
        var scroll = new ScrollView(this);
        scroll.AddView(layout);
        SetContentView(scroll);
        ScreenInsets.Apply(scroll);
    }

    protected override void OnSaveInstanceState(Bundle outState)
    {
        outState.PutBooleanArray("expanded_chapters", _expanded);
        base.OnSaveInstanceState(outState);
    }
}
