using SQLite;
using Microsoft.Maui.Graphics;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SunshineTailwinds.Waitlist.MAUI.Models;

public class Guest : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    private string _guestName = "";

    public string GuestName
    {
        get => _guestName;

        set
        {
            if (_guestName == value)
                return;

            _guestName = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(GuestDisplay));
        }
    }

    private int _adults;

    public int Adults
    {
        get => _adults;

        set
        {
            if (_adults == value)
                return;

            _adults = value;

            OnPropertyChanged();
        }
    }

    private int _children;

    public int Children
    {
        get => _children;

        set
        {
            if (_children == value)
                return;

            _children = value;

            OnPropertyChanged();
        }
    }

    private bool _highChairRequired;

    public bool HighChairRequired
    {
        get => _highChairRequired;

        set
        {
            if (_highChairRequired == value)
                return;

            _highChairRequired = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(HighChairDisplay));
            OnPropertyChanged(nameof(GuestDisplay));
        }
    }

    private string _status = "Waiting";

    public string Status
    {
        get => _status;

        set
        {
            if (_status == value)
                return;

            _status = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusColor));
            OnPropertyChanged(nameof(GuestDisplay));
        }
    }

    private string _tableNumber = "";

    public string TableNumber
    {
        get => _tableNumber;

        set
        {
            if (_tableNumber == value)
                return;

            _tableNumber = value;

            OnPropertyChanged();
        }
    }

    public string TimeAdded { get; set; } = "";

    public DateTime TimeAddedDate { get; set; }
    public DateTime? OrdersInDate { get; set; }
    
    public DateTime? ReservationDateTime { get; set; }
    public int SortOrder { get; set; }



    [Ignore]
    public int WaitMinutes
    {
        get
        {
            if (TimeAddedDate.Year < 2000)
                return 0;

            return (int)(DateTime.Now - TimeAddedDate)
                .TotalMinutes;
        }
    }

    [Ignore]
    public string HighChairDisplay =>
        HighChairRequired ? "✓" : "";
    [Ignore]
    public string GuestDisplay
    {
        get
        {
            string displayName = GuestName;

            if (Status == "Reserved" &&
                ReservationDateTime.HasValue)
            {
                displayName +=
                    $" (RES. @ {ReservationDateTime.Value:h:mm tt})";
            }

            if (HighChairRequired)
            {
                displayName += " 🪑";
            }

            return displayName;
        }
    }

    [Ignore]
    public Color StatusColor =>
 Status switch
 {
     "Reserved" => Color.FromArgb("#B3E5FC"),
     "Seated" => Color.FromArgb("#FFE082"),
     "Orders In" => Color.FromArgb("#F48FB1"),
     _ => Colors.Transparent
 };
}