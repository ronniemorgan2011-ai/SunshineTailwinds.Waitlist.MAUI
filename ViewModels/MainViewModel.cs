using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using SunshineTailwinds.Waitlist.MAUI.Models;
using SunshineTailwinds.Waitlist.MAUI.Services;

namespace SunshineTailwinds.Waitlist.MAUI.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly DatabaseService _database;

    private Guest? _selectedGuest;
    private TableInfo? _selectedTable;

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }

    public ObservableCollection<Guest> Guests { get; set; }

    public ObservableCollection<TableInfo> Tables { get; set; }

    public Guest? SelectedGuest
    {
        get => _selectedGuest;
        set
        {
            _selectedGuest = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentWaitMinutes));
        }
    }
    

    public TableInfo? SelectedTable
    {
        get => _selectedTable;
        set
        {
            _selectedTable = value;
            OnPropertyChanged();
        }
    }

    public int WaitingCount =>
        Guests.Count(g => g.Status == "Waiting");

    public int SeatedCount =>
        Guests.Count(g => g.Status == "Seated");

    public int GuestCount =>
        Guests.Count;

    public int OccupiedCount =>
        Guests.Count(g =>
            !string.IsNullOrWhiteSpace(g.TableNumber));
            public int CurrentWaitMinutes =>
            SelectedGuest?.WaitMinutes ?? 0;
            public int LongestWaitMinutes =>
            Guests.Any()
            ? Guests.Max(g => g.WaitMinutes)
            : 0;

    public MainViewModel()
    {
        _database = new DatabaseService();

        Guests = new ObservableCollection<Guest>();
        Tables = new ObservableCollection<TableInfo>();

        LoadGuests();
        LoadTables();
    }

    public void LoadTables()
    {
        Tables.Clear();

        foreach (var table in _database.GetTables())
        {
            Tables.Add(table);
        }

        OnPropertyChanged(nameof(Tables));
    }

    public void LoadGuests()
    {
        var allGuests = _database.GetGuests();

        // Automatically close Orders In guests after 2 hours
        foreach (var guest in allGuests)
        {
            bool autoClose =
                guest.Status == "Orders In" &&
                guest.OrdersInDate.HasValue &&
                DateTime.Now - guest.OrdersInDate.Value >
                TimeSpan.FromHours(2);

            if (autoClose)
            {
                guest.Status = "Closed";
                _database.UpdateGuest(guest);
            }
        }

        // Retrieve the latest guest information
        allGuests = _database.GetGuests();

        var orderedGuests = allGuests
            .Where(g => g.Status == "Reserved")
            .OrderBy(g => g.ReservationDateTime)
            .Concat(
                allGuests
                    .Where(g => g.Status != "Reserved")
                    .OrderBy(g => g.SortOrder))
            .ToList();

        // Remove guests no longer in the database
        for (int i = Guests.Count - 1; i >= 0; i--)
        {
            if (!orderedGuests.Any(g => g.Id == Guests[i].Id))
            {
                Guests.RemoveAt(i);
            }
        }

        // Update guests without clearing the collection
        for (int i = 0; i < orderedGuests.Count; i++)
        {
            var updatedGuest = orderedGuests[i];

            int existingIndex = -1;

            for (int j = 0; j < Guests.Count; j++)
            {
                if (Guests[j].Id == updatedGuest.Id)
                {
                    existingIndex = j;
                    break;
                }
            }

            // Add a new guest
            if (existingIndex == -1)
            {
                Guests.Insert(i, updatedGuest);
                continue;
            }

            // Move existing guest into the correct position
            if (existingIndex != i)
            {
                Guests.Move(existingIndex, i);
            }

            var existingGuest = Guests[i];

            // Replace only when guest information changed
            bool hasChanged =
                existingGuest.GuestName != updatedGuest.GuestName ||
                existingGuest.Adults != updatedGuest.Adults ||
                existingGuest.Children != updatedGuest.Children ||
                existingGuest.HighChairRequired != updatedGuest.HighChairRequired ||
                existingGuest.Status != updatedGuest.Status ||
                existingGuest.TableNumber != updatedGuest.TableNumber ||
                existingGuest.TimeAdded != updatedGuest.TimeAdded ||
                existingGuest.TimeAddedDate != updatedGuest.TimeAddedDate ||
                existingGuest.OrdersInDate != updatedGuest.OrdersInDate ||
                existingGuest.ReservationDateTime != updatedGuest.ReservationDateTime ||
                existingGuest.SortOrder != updatedGuest.SortOrder;

            if (hasChanged)
            {
                Guests[i] = updatedGuest;
            }
        }

        // Preserve the selected guest when possible
        if (SelectedGuest != null)
        {
            int selectedId = SelectedGuest.Id;

            SelectedGuest = Guests.FirstOrDefault(
                g => g.Id == selectedId);
        }

        // Update summary information
        OnPropertyChanged(nameof(WaitingCount));
        OnPropertyChanged(nameof(SeatedCount));
        OnPropertyChanged(nameof(GuestCount));
        OnPropertyChanged(nameof(OccupiedCount));
        OnPropertyChanged(nameof(CurrentWaitMinutes));
        OnPropertyChanged(nameof(LongestWaitMinutes));
    }

    public void AddGuest(
        string guestName,
        int adults,
        int children,
        bool highChairRequired)
    {
        Guest guest = new Guest
        {
            GuestName = guestName,
            Adults = adults,
            Children = children,
            HighChairRequired = highChairRequired,
            Status = "Waiting",
            TableNumber = "",
            TimeAdded = DateTime.Now.ToShortTimeString(),
            TimeAddedDate = DateTime.Now,
            SortOrder = Guests.Any() ? Guests.Max(g => g.SortOrder) + 1:1

        };

        _database.AddGuest(guest);

        LoadGuests();
    }

    public string AssignSelectedTable()
    {
        if (SelectedGuest == null)
            return "No guest selected.";

        if (SelectedTable == null)
            return "No table selected.";

        SelectedGuest.TableNumber = SelectedTable.Name;

        _database.UpdateGuest(SelectedGuest);

        var selectedGuestId = SelectedGuest.Id;

        LoadGuests();

        SelectedGuest =
            Guests.FirstOrDefault(
                g => g.Id == selectedGuestId);

        return "";
    }

    public string SeatSelectedGuest()
   {
        if (SelectedGuest == null)
            return "No guest selected.";
        if (string.IsNullOrWhiteSpace(SelectedGuest.TableNumber))
        {
            return "Please assign a table before seating the guest.";
        }

        var allGuests = _database.GetAllGuests();
        bool tableOccupied =
        allGuests.Any(g =>
         g.Id != SelectedGuest.Id &&
         !string.IsNullOrWhiteSpace(g.TableNumber) &&
         !string.IsNullOrWhiteSpace(SelectedGuest.TableNumber) &&
         g.TableNumber.Trim().Equals(
             SelectedGuest.TableNumber.Trim(),
             StringComparison.OrdinalIgnoreCase) &&
         (g.Status == "Seated" ||
          g.Status == "Orders In"));

        if (tableOccupied)
        {
            return $"Table {SelectedGuest.TableNumber} is currently occupied.";
        }

        SelectedGuest.Status = "Seated";

        _database.UpdateGuest(SelectedGuest);

        LoadGuests();

        return "";
    }

    public void ReturnGuestToWaiting()
    {
        if (SelectedGuest == null)
            return;

        SelectedGuest.Status = "Waiting";
        SelectedGuest.TableNumber = "";

        _database.UpdateGuest(SelectedGuest);

        LoadGuests();
    }

    public void OrdersInSelectedGuest()
    {
        if (SelectedGuest == null)
            return;

        SelectedGuest.Status = "Orders In";

        SelectedGuest.OrdersInDate = DateTime.Now;

        _database.UpdateGuest(SelectedGuest);

        LoadGuests();
    }

    public void CloseSelectedGuest()
    {
        if (SelectedGuest == null)
            return;

        SelectedGuest.Status = "Closed";
        SelectedGuest.TableNumber = "";

        _database.UpdateGuest(SelectedGuest);

        LoadGuests();
    }

    public void RemoveSelectedGuest()
    {
        if (SelectedGuest == null)
            return;

        _database.DeleteGuest(SelectedGuest);

        SelectedGuest = null;

        LoadGuests();
    }

    public void ClearGuests()
    {
        _database.ClearGuests();

        LoadGuests();
    }

    public void MoveSelectedGuestUp()
    {
        if (SelectedGuest == null)
            return;

        var guestAbove = Guests
            .Where(g => g.SortOrder < SelectedGuest.SortOrder)
            .OrderByDescending(g => g.SortOrder)
            .FirstOrDefault();

        if (guestAbove == null)
            return;

        int temp = SelectedGuest.SortOrder;

        SelectedGuest.SortOrder = guestAbove.SortOrder;
        guestAbove.SortOrder = temp;

        _database.UpdateGuest(SelectedGuest);
        _database.UpdateGuest(guestAbove);

        LoadGuests();
    }

    public void MoveSelectedGuestDown()
    {
        if (SelectedGuest == null)
            return;

        var guestBelow = Guests
            .Where(g => g.SortOrder > SelectedGuest.SortOrder)
            .OrderBy(g => g.SortOrder)
            .FirstOrDefault();

        if (guestBelow == null)
            return;

        int temp = SelectedGuest.SortOrder;

        SelectedGuest.SortOrder = guestBelow.SortOrder;
        guestBelow.SortOrder = temp;

        _database.UpdateGuest(SelectedGuest);
        _database.UpdateGuest(guestBelow);

        LoadGuests();
    }

    public void AddReservation(
    string guestName,
    int adults,
    int children,
    bool highChair,
    DateTime reservationTime)
    {
        if (string.IsNullOrWhiteSpace(guestName))
            return;

        Guest guest = new()
        {
            GuestName = guestName,
            Adults = adults,
            Children = children,
            HighChairRequired = highChair,
            Status = "Reserved",
            ReservationDateTime = reservationTime,
            TimeAddedDate = DateTime.Now,
            TimeAdded = DateTime.Now.ToShortTimeString()
        };

        _database.AddGuest(guest);

        LoadGuests();
    }

}