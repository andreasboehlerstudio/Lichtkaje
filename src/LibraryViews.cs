using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lichtkaje;

public partial class MainWindow
{
    // One virtualized ListBox item per row, regardless of library size.
    public sealed record GalleryRow(object[] Items,int Columns,DataTemplate Card);
    PeriodGroup[] groups=[];
    MediaPeriod? scope;
    int columnCount;
    bool adjustingView;
    bool IsCalendar => YearsView.IsChecked==true || MonthsView.IsChecked==true;

    void ViewChanged(object sender,RoutedEventArgs e)
    {
        if(!ready || adjustingView)return;
        if(sender==YearsView) scope=null;
        if(sender==MonthsView) scope=scope is {Year:>0} period ? new MediaPeriod(period.Year) : null;
        Filter();
    }

    void OpenPeriod(object sender,RoutedEventArgs e)
    {
        if(sender is not Button {DataContext:PeriodGroup group})return;
        scope=group.Period;
        (YearsView.IsChecked==true && group.Period.Year>0 ? MonthsView : GridView).IsChecked=true;
    }

    void ClearPeriod(object sender,RoutedEventArgs e)
    {
        scope=null;
        Filter();
    }

    void ResetFilters()
    {
        adjustingView=true;
        scope=null;
        Query.Clear();
        ((RadioButton)Filters.Children[0]).IsChecked=true;
        adjustingView=false;
    }

    void ResetLibrary(object sender,RoutedEventArgs e)
    {
        if(all.Count==0){ShowPage(0);return;}
        ResetFilters();
        Filter();
    }

    void Filter(Asset? focus=null)
    {
        if(adjustingView)return;
        string type=Filters.Children.OfType<RadioButton>().FirstOrDefault(f=>f.IsChecked==true)?.Content.ToString()??"Alle";
        string text=Query.Text.Trim();
        visible=all.Where(a=> (scope==null || scope.Value.Contains(a)) && (type switch
        {
            "Fotos"=>a.Kind=="Foto","Live Photos"=>a.Kind=="Live Photo","Videos"=>a.Kind=="Video",
            "Bearbeitet"=>a.HasRender, "Ohne Fassung"=>a.MissingRender,"Weitere"=>a.Kind=="Weitere",_=>true
        }) && (text.Length==0 || a.Parts.Any(p=>p.Relative.Contains(text,StringComparison.OrdinalIgnoreCase)))).ToList();

        bool calendar=IsCalendar;
        bool list=ListView.IsChecked==true;
        bool details=!calendar && visible.Count>0;
        InspectorPanel.Visibility=details ? Visibility.Visible : Visibility.Collapsed;
        InspectorColumn.MinWidth=details ? 280 : 0;
        InspectorColumn.Width=details ? new GridLength(.48,GridUnitType.Star) : new GridLength(0);
        BrowserArea.Margin=details ? new Thickness(0,0,14,0) : new Thickness(0);
        PeriodBar.Visibility=scope.HasValue ? Visibility.Visible : Visibility.Collapsed;
        PeriodTitle.Text=scope?.Label ?? "";
        MatchCount.Text=visible.Count==1 ? "1 Medium" : $"{Fmt.Number(visible.Count)} Medien";
        PickVisible.IsEnabled=visible.Count>0;
        EmptyLibrary.Visibility=visible.Count==0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyHint.Text=all.Count==0 ? "Noch keine Quelle eingelesen" : "Keine passenden Medien";
        EmptyAction.Content=all.Count==0 ? "Quelle wählen" : "Alle Filter zurücksetzen";

        AssetsList.Visibility=list && details ? Visibility.Visible : Visibility.Collapsed;
        Gallery.Visibility=!list && visible.Count>0 ? Visibility.Visible : Visibility.Collapsed;
        focus??=AssetsList.SelectedItem as Asset;
        groups=calendar ? PeriodGroup.Create(visible,MonthsView.IsChecked==true) : [];
        if(AssetsList.ItemsSource is not List<Asset> previous || !visible.SequenceEqual(previous))
            AssetsList.ItemsSource=visible;
        AssetsList.SelectedItem=focus!=null && visible.Contains(focus) ? focus : visible.FirstOrDefault();
        if(calendar)
        {
            previewNumber++;
            inspected=null;
            ExactPreview.Source=null;
        }
        else if(page==1 && inspected==null && AssetsList.SelectedItem is Asset a) ShowDetails(a);
        if(list && AssetsList.SelectedItem!=null)AssetsList.ScrollIntoView(AssetsList.SelectedItem);
        RefreshGallery(true);
        UpdateHiddenCount();
    }

    void InspectTile(object sender,RoutedEventArgs e)
    {
        if(sender is Button {DataContext:Asset item}) AssetsList.SelectedItem=item;
    }
    void GalleryResized(object sender,SizeChangedEventArgs e)
    {
        if(ready && e.WidthChanged)RefreshGallery(false);
    }
    void RefreshGallery(bool force)
    {
        if(Gallery.Visibility!=Visibility.Visible)
        {
            Gallery.ItemsSource=null;
            return;
        }
        var width=Gallery.ActualWidth;
        if(width<=0)return; // The first layout will raise SizeChanged.
        int min=YearsView.IsChecked==true ? 294 : MonthsView.IsChecked==true ? 235 : 150;
        int columns=Math.Max(1,(int)((width-14)/min));
        if(!force && columnCount==columns)return;
        int firstIndex=0;
        if(!force && Gallery.ItemsSource is GalleryRow[] existing)
        {
            // Keep the first visible row when resizing, even across a column boundary.
            var viewport=FindScrollViewer(Gallery);
            if(viewport!=null && viewport.ExtentHeight>0)
                firstIndex=(int)(viewport.VerticalOffset*existing.Length/viewport.ExtentHeight)*columnCount;
        }
        else if(!IsCalendar)firstIndex=Math.Max(0,AssetsList.SelectedIndex);
        columnCount=columns;
        var card=(DataTemplate)FindResource(IsCalendar ? "PeriodCard" : "PhotoCard");
        IEnumerable<object> items=IsCalendar ? groups : visible;
        var rows=items.Chunk(columns).Select(chunk=>new GalleryRow(chunk,columns,card)).ToArray();
        Gallery.ItemsSource=rows;
        if(rows.Length>0)Gallery.ScrollIntoView(rows[Math.Min(rows.Length-1,firstIndex/columns)]);
    }

    static ScrollViewer? FindScrollViewer(DependencyObject parent)
    {
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(parent);i++)
        {
            var child=VisualTreeHelper.GetChild(parent,i);
            if(child is ScrollViewer viewer)return viewer;
            if(FindScrollViewer(child) is ScrollViewer nested)return nested;
        }
        return null;
    }

    void UpdateHiddenCount()
    {
        int hidden=all.Count(a=>a.Selected)-visible.Count(a=>a.Selected);
        HiddenCount.Visibility=hidden>0 ? Visibility.Visible : Visibility.Collapsed;
        HiddenCount.Text=$"Davon {Fmt.Number(hidden)} ausgeblendet";
    }
    bool IncludeHidden()
    {
        if(HiddenCount.Visibility!=Visibility.Visible)return true;
        return Confirm($"{Picked.Text}\n{HiddenCount.Text}\n\nAuch die ausgeblendeten Medien übertragen? Um nur die Treffer zu übertragen, wähle in der Mediathek „Nur sichtbare auswählen“.","Auswahl prüfen");
    }
}
