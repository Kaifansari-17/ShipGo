
using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class SqlHelper
{
    private readonly string _conn;
    public SqlHelper(IConfiguration config)
    {
        _conn = config.GetConnectionString("DefaultConnection");
    }

    public SqlConnection GetConnection()
    {
        var conn = new SqlConnection(_conn);
        conn.Open();
        return conn;
    }

    public int ExecuteProcScalarInt(string procName, params SqlParameter[] parameters)
    {
        using var conn = GetConnection();
        using var cmd = new SqlCommand(procName, conn) { CommandType = CommandType.StoredProcedure };
        if (parameters != null) cmd.Parameters.AddRange(parameters);
        var result = cmd.ExecuteScalar();
        return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
    }

    public void ExecuteProc(string procName, params SqlParameter[] parameters)
    {
        using var conn = GetConnection();
        using var cmd = new SqlCommand(procName, conn) { CommandType = CommandType.StoredProcedure };
        if (parameters != null) cmd.Parameters.AddRange(parameters);
        cmd.ExecuteNonQuery();
    }
}





