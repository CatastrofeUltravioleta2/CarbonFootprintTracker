using System;
using System.Collections.Generic;
using System.Linq;
using SQLite;


public class SQLManager<T> where T : new()
{
    private readonly string _dataSource;

    public SQLManager(string path)
    {
        _dataSource = path + ".sqlite";

        // Ensure table exists
        using var conn = CreateConnection();
        conn.CreateTable<T>();
    }

    private SQLiteConnection CreateConnection()
    {
        var options = new SQLiteConnectionString(_dataSource, false);
        return new SQLiteConnection(options);
    }
    public List<T> GetAll()
    {
        using var conn = CreateConnection();
        var allElements = conn.Table<T>().ToList();
        conn.Close();
        return allElements;

    }

    public T GetByPk(object primaryKey)
    {
        using var conn = CreateConnection();
        var element = conn.Find<T>(primaryKey);
        conn.Close();
        return element;
    }

    public void Insert(T item)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        using var conn = CreateConnection();
        conn.Insert(item);
        conn.Close();
    }

    public void InsertOrReplace(T item)
    {
        if (item == null) throw new ArgumentNullException(nameof(item));
        using var conn = CreateConnection();
        conn.InsertOrReplace(item);
        conn.Close();
    }

    public void SaveAll(List<T> items)
    {
        if (items == null) throw new ArgumentNullException(nameof(items));
        using var conn = CreateConnection();

        foreach (var it in items)
        {
            conn.InsertOrReplace(it);
        }
        conn.Close();

    }
    public int DeleteByPk(object primaryKey)
    {
        using var conn = CreateConnection();
        var deletedValue = conn.Delete<T>(primaryKey);
        conn.Close();
        return deletedValue;
    }

}

