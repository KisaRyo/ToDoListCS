namespace ToDoList;

using System.Collections.ObjectModel;
using System.Text.Json;
using System.ComponentModel; // Required for INotifyPropertyChanged

public partial class MainPage : ContentPage
{
    public ObservableCollection<ToDoClass> ToDoItems { get; set; } = new ObservableCollection<ToDoClass>();
    public ObservableCollection<LogItem> ActionLogs { get; set; } = new ObservableCollection<LogItem>();

    private int _nextId = 1;
    private ToDoClass _selectedItem;
    private int _idToDelete = -1;

    public MainPage()
    {
        InitializeComponent();
        todoLV.ItemsSource = ToDoItems;
        logsLV.ItemsSource = ActionLogs; 
        
        LoadTasks(); 
        LoadLogs(); // Load our logs on startup!
    }

    // --- NEW: Log Persistence ---
    private void SaveLogs()
    {
        string jsonText = JsonSerializer.Serialize(ActionLogs);
        Preferences.Default.Set("SavedLogs", jsonText);
    }

    private void LoadLogs()
    {
        string jsonText = Preferences.Default.Get("SavedLogs", string.Empty);
        if (!string.IsNullOrEmpty(jsonText))
        {
            var loadedLogs = JsonSerializer.Deserialize<ObservableCollection<LogItem>>(jsonText);
            if (loadedLogs != null)
            {
                foreach(var log in loadedLogs) ActionLogs.Add(log);
            }
        }
    }

    private void SaveStateForUndo(string logMessage)
    {
        string currentState = JsonSerializer.Serialize(ToDoItems);
        string time = DateTime.Now.ToString("HH:mm:ss");

        ActionLogs.Insert(0, new LogItem 
        { 
            DisplayText = $"[{time}] {logMessage}", 
            Snapshot = currentState,
            CanUndo = true 
        });

        SaveLogs(); // Save the logs every time a new one is added
    }

    private void UndoFromLog(object sender, EventArgs e)
    {
        var button = sender as Button;
        var logItem = button?.BindingContext as LogItem;

        if (logItem != null && !string.IsNullOrEmpty(logItem.Snapshot) && logItem.CanUndo)
        {
            // 1. THE BUG FIX: Save the CURRENT state BEFORE we travel back in time.
            // This creates a new log entry at the top, allowing the user to "Redo" their Undo!
            SaveStateForUndo("Restored to a previous state");

            // 2. Disable the undo button on the log item we just clicked
            logItem.CanUndo = false;
            SaveLogs(); 

            // 3. Perform the actual time travel
            var loadedItems = JsonSerializer.Deserialize<ObservableCollection<ToDoClass>>(logItem.Snapshot);
            
            ToDoItems.Clear();
            foreach(var item in loadedItems)
            {
                ToDoItems.Add(item);
            }

            SaveTasks(); 
            logsModal.IsVisible = false; 
        }
    }

    private void OpenLogsModal(object sender, EventArgs e) => logsModal.IsVisible = true;
    private void CloseLogsModal(object sender, EventArgs e) => logsModal.IsVisible = false;

    private void AddToDoItem(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(titleEntry.Text))
        {
            DisplayAlert("Wait!", "Please enter a title for your To-Do.", "OK");
            return;
        }

        SaveStateForUndo($"Added task: '{titleEntry.Text}'");

        var newItem = new ToDoClass
        {
            id = _nextId++,
            title = titleEntry.Text,
            detail = detailsEntry.Text,
            isCompleted = false
        };

        ToDoItems.Add(newItem);
        titleEntry.Text = string.Empty;
        detailsEntry.Text = string.Empty;
        titleEntry.Focus(); 
        SaveTasks(); 
    }

    private void ConfirmDelete(object sender, EventArgs e)
    {
        var itemToRemove = ToDoItems.FirstOrDefault(t => t.id == _idToDelete);
        if (itemToRemove != null)
        {
            SaveStateForUndo($"Deleted task: '{itemToRemove.title}'");
            ToDoItems.Remove(itemToRemove);
            SaveTasks(); 
        }
        deleteModal.IsVisible = false;
        _idToDelete = -1;
    }

    private void SaveEditModal(object sender, EventArgs e)
    {
        if (_selectedItem != null)
        {
            if (string.IsNullOrWhiteSpace(editTitleEntry.Text))
            {
                DisplayAlert("Wait!", "The title cannot be empty.", "OK");
                return;
            }

            SaveStateForUndo($"Edited task: changed '{_selectedItem.title}' to '{editTitleEntry.Text}'");

            _selectedItem.title = editTitleEntry.Text;
            _selectedItem.detail = editDetailsEntry.Text;
            
            SaveTasks(); 
            editModal.IsVisible = false; 
            _selectedItem = null;
        }
    }

    private void SaveTaskState(object sender, CheckedChangedEventArgs e) => SaveTasks();

    private void SaveTasks()
    {
        string jsonText = JsonSerializer.Serialize(ToDoItems);
        Preferences.Default.Set("SavedTasks", jsonText);
    }

    private void LoadTasks()
    {
        string jsonText = Preferences.Default.Get("SavedTasks", string.Empty);
        if (!string.IsNullOrEmpty(jsonText))
        {
            var loadedItems = JsonSerializer.Deserialize<ObservableCollection<ToDoClass>>(jsonText);
            if (loadedItems != null)
            {
                foreach(var item in loadedItems) ToDoItems.Add(item);
                if (ToDoItems.Any()) _nextId = ToDoItems.Max(t => t.id) + 1;
            }
        }
    }

    private void TitleEntry_Completed(object sender, EventArgs e) => detailsEntry.Focus();
    
    private void EditTitleEntry_Completed(object sender, EventArgs e) => editDetailsEntry.Focus();
    
    private void OpenEditModal(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button != null && int.TryParse(button.ClassId, out int idToEdit))
        {
            _selectedItem = ToDoItems.FirstOrDefault(t => t.id == idToEdit);
            if (_selectedItem != null)
            {
                editTitleEntry.Text = _selectedItem.title;
                editDetailsEntry.Text = _selectedItem.detail;
                editModal.IsVisible = true;
            }
        }
    }
    
    private void CloseEditModal(object sender, EventArgs e)
    {
        editModal.IsVisible = false;
        _selectedItem = null;
    }
    
    private void DeleteToDoItem(object sender, EventArgs e)
    {
        var button = sender as Button;
        if (button != null && int.TryParse(button.ClassId, out int idToDelete))
        {
            _idToDelete = idToDelete;     
            deleteModal.IsVisible = true; 
        }
    }
    
    private void CancelDelete(object sender, EventArgs e)
    {
        deleteModal.IsVisible = false;
        _idToDelete = -1;
    }
    
    private void todoLV_ItemTapped(object sender, ItemTappedEventArgs e) => ((ListView)sender).SelectedItem = null;
}

// --- LOG ITEM CLASS MUST BE OUTSIDE THE MAINPAGE CLASS ---
public class LogItem : INotifyPropertyChanged
{
    public string DisplayText { get; set; }
    public string Snapshot { get; set; }

    private bool _canUndo = true;
    public bool CanUndo
    {
        get => _canUndo;
        set
        {
            if (_canUndo != value)
            {
                _canUndo = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanUndo)));
            }
        }
    }

    public event PropertyChangedEventHandler PropertyChanged;
}