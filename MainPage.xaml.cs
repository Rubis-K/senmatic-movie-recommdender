using System.Net.Http.Json;

namespace MauiApp1;

public partial class MainPage : ContentPage
{
    private const string RecommendUrl = "http://172.193.60.120/recommend";
    private const double MaxContentWidth = 1100;

    private readonly HttpClient _httpClient = new HttpClient
    {
        Timeout = TimeSpan.FromSeconds(60)
    };

    private static readonly string[] Categories = { "All", "serious", "entertainment", "other" };
    private static readonly string[] Tones = { "All", "Happy", "Surprising", "Angry", "Suspenseful", "Sad" };
    private static readonly string[] Suggestions =
    {
        "A heist with a clever twist",
        "Feel-good story about friendship",
        "Slow-burn psychological thriller",
        "Epic space adventure",
    };

    private string _selectedCategory = "All";
    private string _selectedTone = "All";
    private bool _isLoading;

    public MainPage()
    {
        InitializeComponent();

        foreach (var suggestion in Suggestions)
        {
            var button = new Button
            {
                Text = suggestion,
                Style = (Style)Resources["SuggestionButton"],
            };
            button.Clicked += OnSuggestionClicked;
            SuggestionChips.Children.Add(button);
        }

        BuildChips(CategoryChips, Categories, () => _selectedCategory, value => _selectedCategory = value);
        BuildChips(ToneChips, Tones, () => _selectedTone, value => _selectedTone = value);

        MoviesListView.ItemsSource = new List<MovieResult>();
        SizeChanged += OnPageSizeChanged;
    }

    private static Color Res(string key) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : Colors.Gray;

    // ------------------------------------------------------------------
    // Search
    // ------------------------------------------------------------------

    private async void OnGetMoviesClicked(object? sender, EventArgs e)
    {
        if (_isLoading)
            return;

        string query = QueryEntry.Text?.Trim() ?? "";

        if (string.IsNullOrEmpty(query))
        {
            QueryHint.IsVisible = true;
            QueryBorder.Stroke = Res("CineAccent");
            QueryEntry.Focus();
            return;
        }

        QueryHint.IsVisible = false;
        ErrorBanner.IsVisible = false;
        SetLoading(true);

        try
        {
            var payload = new { query = query, category = _selectedCategory, tone = _selectedTone };
            var response = await _httpClient.PostAsJsonAsync(RecommendUrl, payload);

            if (!response.IsSuccessStatusCode)
            {
                ShowError($"The server responded with {(int)response.StatusCode} {response.ReasonPhrase}.");
                return;
            }

            var movies = await response.Content.ReadFromJsonAsync<List<MovieResult>>() ?? new List<MovieResult>();
            MoviesListView.ItemsSource = movies;

            ResultsCountLabel.Text = movies.Count == 0
                ? ""
                : $"{movies.Count} {(movies.Count == 1 ? "match" : "matches")}";

            if (movies.Count == 0)
            {
                SetEmptyState("🔍", "No matches found",
                    "Try describing it differently, or set Category and Emotional tone back to All.");
            }
        }
        catch (TaskCanceledException)
        {
            ShowError("The request timed out. Check your connection and try again.");
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
        finally
        {
            SetLoading(false);
        }
    }

    private void OnQueryCompleted(object? sender, EventArgs e) => OnGetMoviesClicked(sender, e);

    private void OnSuggestionClicked(object? sender, EventArgs e)
    {
        if (sender is Button button)
        {
            QueryEntry.Text = button.Text;
            OnGetMoviesClicked(sender, e);
        }
    }

    private void SetLoading(bool isLoading)
    {
        _isLoading = isLoading;
        GetMoviesButton.IsEnabled = !isLoading;
        GetMoviesButton.Text = isLoading ? "Finding films…" : "Get recommendations";
        LoadingIndicator.IsVisible = isLoading;
        LoadingIndicator.IsRunning = isLoading;
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorBanner.IsVisible = true;
    }

    private void SetEmptyState(string icon, string title, string message)
    {
        EmptyIcon.Text = icon;
        EmptyTitle.Text = title;
        EmptyMessage.Text = message;
    }

    // ------------------------------------------------------------------
    // Filter chips
    // ------------------------------------------------------------------

    private void BuildChips(FlexLayout host, IEnumerable<string> options, Func<string> getSelected, Action<string> setSelected)
    {
        foreach (var option in options)
        {
            var label = new Label
            {
                Text = option == "All" ? "All" : Capitalize(option),
                FontSize = 13,
                FontFamily = "OpenSansSemibold",
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center,
            };

            var chip = new Border
            {
                Content = label,
                Padding = new Thickness(16, 8),
                Margin = new Thickness(0, 0, 8, 8),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
                ClassId = option,
            };
            SemanticProperties.SetDescription(chip, $"{label.Text} filter");

            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) =>
            {
                setSelected(option);
                StyleChips(host, getSelected());
            };
            chip.GestureRecognizers.Add(tap);

            host.Children.Add(chip);
        }

        StyleChips(host, getSelected());
    }

    private static void StyleChips(FlexLayout host, string selected)
    {
        var accent = Res("CineAccent");
        var onAccent = Res("CineOnAccent");
        var raised = Res("CineSurfaceRaised");
        var line = Res("CineLine");
        var text = Res("CineText");

        foreach (var child in host.Children)
        {
            if (child is not Border chip || chip.Content is not Label label)
                continue;

            bool isSelected = chip.ClassId == selected;
            chip.BackgroundColor = isSelected ? accent : raised;
            chip.Stroke = isSelected ? accent : line;
            label.TextColor = isSelected ? onAccent : text;
            SemanticProperties.SetHint(chip, isSelected ? "Selected" : "Double tap to select");
        }
    }

    private static string Capitalize(string value) =>
        string.IsNullOrEmpty(value) ? value : char.ToUpper(value[0]) + value[1..];

    // ------------------------------------------------------------------
    // Focus styling & responsive layout
    // ------------------------------------------------------------------

    private void OnQueryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (QueryHint.IsVisible && !string.IsNullOrWhiteSpace(e.NewTextValue))
        {
            QueryHint.IsVisible = false;
            QueryBorder.Stroke = Res(QueryEntry.IsFocused ? "CineAccent" : "CineLine");
        }
    }

    private void OnEntryFocused(object? sender, FocusEventArgs e)
    {
        QueryBorder.Stroke = Res("CineAccent");
    }

    private void OnEntryUnfocused(object? sender, FocusEventArgs e)
    {
        if (!QueryHint.IsVisible)
            QueryBorder.Stroke = Res("CineLine");
    }

    private void OnPageSizeChanged(object? sender, EventArgs e)
    {
        if (Width <= 0)
            return;

        // Center content and cap its width on large windows.
        double side = Math.Max(Width < 600 ? 16 : 28, (Width - MaxContentWidth) / 2);
        MoviesListView.Margin = new Thickness(side, 0);

        // Two result columns on wide windows, one on phones.
        ResultsLayout.Span = Width - side * 2 >= 860 ? 2 : 1;
    }
}

public class MovieResult
{
    public string Title { get; set; } = "";
    public string Poster { get; set; } = "";
    public string Description { get; set; } = "";
    public string Category { get; set; } = "";
    public string Tone { get; set; } = "";

    public bool HasCategory => !string.IsNullOrWhiteSpace(Category);
    public bool HasTone => !string.IsNullOrWhiteSpace(Tone);
}
