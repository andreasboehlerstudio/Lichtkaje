using System.ComponentModel;
using System.Globalization;

namespace Lichtkaje;

// null scope means every date. A zero year is reserved for media without a timestamp.
public readonly record struct MediaPeriod(int Year, int Month=0)
{
    static readonly CultureInfo German=CultureInfo.GetCultureInfo("de-DE");
    public string Label => Year==0 ? "Ohne Datum" : Month==0 ? Year.ToString("D4") :
        new DateTime(Year,Month,1).ToString("MMMM yyyy",German);
    public bool Contains(Asset asset) => From(asset,Month!=0)==this;
    public static MediaPeriod From(Asset asset,bool byMonth) =>
        asset.LocalDate is DateTime d ? new(d.Year,byMonth?d.Month:0) : default;
}

public sealed class PeriodGroup : INotifyPropertyChanged
{
    public MediaPeriod Period { get; }
    public Asset[] Items { get; }
    public Asset Cover { get; }
    public string Caption { get; }
    public event PropertyChangedEventHandler? PropertyChanged;
    public bool? Selected
    {
        get => Items.All(a=>a.Selected) ? true : Items.Any(a=>a.Selected) ? null : false;
        set
        {
            foreach(var asset in Items) asset.Selected=value==true;
            NotifySelection();
        }
    }

    public void NotifySelection()=>PropertyChanged?.Invoke(this,new(nameof(Selected)));
    PeriodGroup(IGrouping<MediaPeriod,Asset> group)
    {
        Period=group.Key;
        Items=group.ToArray();
        Cover=Items.FirstOrDefault(a=>a.Preview.IsImage) ?? Items[0];
        Caption=(Items.Length==1 ? "1 Medium" : Fmt.Number(Items.Length)+" Medien")+"   ·   "+Fmt.Size(Items.Sum(a=>a.Size));
    }

    public static PeriodGroup[] Create(IEnumerable<Asset> filtered,bool byMonth) => filtered
        .GroupBy(a=>MediaPeriod.From(a,byMonth))
        .OrderByDescending(g=>g.Key.Year).ThenByDescending(g=>g.Key.Month)
        .Select(g=>new PeriodGroup(g)).ToArray();
}
