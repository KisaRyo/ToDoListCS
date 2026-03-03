namespace ToDoList;

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

public class ToDoClass : INotifyPropertyChanged
{
    public ToDoClass()
    {
    }
    
    int _id;
    string _title;
    string _detail;

    public int id 
    { 
        get { return _id; } 
        set { _id = value; OnPropertyChanged(); } 
    }
    
    public string title 
    { 
        get { return _title; } 
        set { _title = value; OnPropertyChanged(); } 
    }
    
    public string detail 
    { 
        get { return _detail; } 
        set { _detail = value; OnPropertyChanged(); } 
    }
    
    bool _isCompleted;
    public bool isCompleted 
    { 
        get { return _isCompleted; } 
        set { _isCompleted = value; OnPropertyChanged(); } 
    }
    
    public event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}