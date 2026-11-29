using Android.App;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace DrinkWater.Android;

[Activity(Label = "@string/guide_title", Exported = false, Theme = "@style/MainTheme")]
public class GuideActivity : LocalizedActivity
{
    private static readonly (int Title, int Body)[] Chapters =
    [
        (Resource.String.guide_start_title, Resource.String.guide_start_body),
        (Resource.String.guide_today_title, Resource.String.guide_today_body),
        (Resource.String.guide_profile_title, Resource.String.guide_profile_body),
        (Resource.String.guide_reminders_title, Resource.String.guide_reminders_body),
        (Resource.String.guide_backup_title, Resource.String.guide_backup_body),
        (Resource.String.guide_help_title, Resource.String.guide_help_body)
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
        layout.AddView(new TextView(this) { Text = GetString(Resource.String.guide_title), TextSize = 26, Typeface = Typeface.DefaultBold });
        layout.AddView(new TextView(this) { Text = GetString(Resource.String.guide_intro), TextSize = 16 });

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

            var body = new TextView(this) { Text = GetString(chapter.Body), TextSize = 16 };
            body.SetPadding(Dp(12), Dp(12), Dp(12), Dp(8));
            layout.AddView(body, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
            void UpdateChapter()
            {
                button.Text = $"{GetString(chapter.Title)} – {GetString(_expanded[index] ? Resource.String.guide_hide : Resource.String.guide_show)}";
                body.Visibility = _expanded[index] ? ViewStates.Visible : ViewStates.Gone;
            }
            button.Click += (_, _) => { _expanded[index] = !_expanded[index]; UpdateChapter(); };
            UpdateChapter();
        }

        var back = new Button(this) { Text = GetString(Resource.String.guide_back) };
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
