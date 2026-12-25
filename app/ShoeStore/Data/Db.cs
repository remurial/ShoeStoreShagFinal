using Npgsql;

namespace ShoeStore.Data;

public class Db(NpgsqlDataSource source)
{
    public List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map, params object?[] args)
    {
        using var cmd = Command(sql, args);
        using var reader = cmd.ExecuteReader();
        var list = new List<T>();
        while (reader.Read()) list.Add(map(reader));
        return list;
    }

    public int Execute(string sql, params object?[] args)
    {
        using var cmd = Command(sql, args);
        return cmd.ExecuteNonQuery();
    }

    public object? Scalar(string sql, params object?[] args)
    {
        using var cmd = Command(sql, args);
        return cmd.ExecuteScalar();
    }

    public NpgsqlConnection Open() => source.OpenConnection();

    private NpgsqlCommand Command(string sql, object?[] args)
    {
        var cmd = source.CreateCommand(sql);
        foreach (var a in args) cmd.Parameters.Add(new NpgsqlParameter { Value = a ?? DBNull.Value });
        return cmd;
    }
}
