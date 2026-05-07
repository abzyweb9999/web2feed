using System.Collections.ObjectModel;

namespace AiApiApp.Views;

public partial class FeedPage : ContentPage
{
	public ObservableCollection<FeedItemMock> FeedItems { get; set; }

	public FeedPage()
	{
		InitializeComponent();

		FeedItems = new ObservableCollection<FeedItemMock>
		{
			new FeedItemMock { 
				SourceName = "NVIDIA News", 
				Title = "New Blackwell GPU Architecture Announced", 
				Description = "NVIDIA today unveiled its next-generation Blackwell platform, enabling organizations to build and run real-time generative AI on trillion-parameter large language models.",
				RelativeTime = "2h ago",
				SourceColor = Color.FromArgb("#76B900")
			},
			new FeedItemMock { 
				SourceName = "Apple Blog", 
				Title = "WWDC 2026: What to Expect", 
				Description = "Rumors suggest a major overhaul of Siri powered by the latest on-device LLMs and a new 'AI Agent' framework for developers.",
				RelativeTime = "5h ago",
				SourceColor = Color.FromArgb("#A2AAAD")
			},
			new FeedItemMock { 
				SourceName = "Local Doctor", 
				Title = "Holiday Notice: Practice Closed", 
				Description = "The practice will be closed from May 10th to May 15th for spring break. In case of emergencies, please contact the local hospital.",
				RelativeTime = "1d ago",
				SourceColor = Color.FromArgb("#FF5252")
			}
		};

		FeedList.ItemsSource = FeedItems;
	}

	private async void OnAddSourceClicked(object sender, EventArgs e)
	{
		await Shell.Current.GoToAsync($"/{nameof(AddSourcePage)}");
	}
}

public class FeedItemMock
{
	public string? SourceName { get; set; }
	public string? Title { get; set; }
	public string? Description { get; set; }
	public string? RelativeTime { get; set; }
	public Color? SourceColor { get; set; }
}
