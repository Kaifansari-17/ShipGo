using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;

public class ShipmentService
{
    private readonly SqlHelper _sql;
    public ShipmentService(Microsoft.Extensions.Configuration.IConfiguration config)
    {
        _sql = new SqlHelper(config);
    }

    public int CreateShipment(string shipmentRef, int customerId, int originPortId, int destinationPortId, DateTime? estDepart, DateTime? estArrival, string notes)
    {
        using var conn = _sql.GetConnection();
        using var cmd = new SqlCommand("sp_CreateShipment", conn) { CommandType = CommandType.StoredProcedure };

        cmd.Parameters.AddWithValue("@ShipmentRef", shipmentRef);
        cmd.Parameters.AddWithValue("@CustomerId", customerId);
        cmd.Parameters.AddWithValue("@OriginPortId", originPortId);
        cmd.Parameters.AddWithValue("@DestinationPortId", destinationPortId);
        cmd.Parameters.AddWithValue("@EstimatedDeparture", (object)estDepart ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@EstimatedArrival", (object)estArrival ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Status", "Created");
        cmd.Parameters.AddWithValue("@Notes", (object)notes ?? DBNull.Value);

        var outParam = new SqlParameter("@NewShipmentId", SqlDbType.Int) { Direction = ParameterDirection.Output };
        cmd.Parameters.Add(outParam);

        cmd.ExecuteNonQuery();
        return (int)outParam.Value;
    }

    public void UpdateShipmentStatus(int shipmentId, string status, string updatedBy, string remarks)
    {
        using var conn = _sql.GetConnection();
        using var cmd = new SqlCommand("sp_UpdateShipmentStatus", conn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@ShipmentId", shipmentId);
        cmd.Parameters.AddWithValue("@Status", status);
        cmd.Parameters.AddWithValue("@UpdatedBy", (object)updatedBy ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@Remarks", (object)remarks ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    // Basic ETA prediction algorithm: use historical average transit days for origin/destination,
    // apply exponential smoothing / weighted average with a buffer based on variance.
    public (DateTime predictedArrival, double confidence) PredictEta(int originPortId, int destinationPortId, DateTime departureDate)
    {
        using var conn = _sql.GetConnection();
        using var cmd = new SqlCommand(@"
            SELECT TransitDays FROM PortTransitHistory
            WHERE OriginPortId=@Origin AND DestinationPortId=@Dest
            ORDER BY ActualDeparture DESC", conn)
        {
            CommandType = CommandType.Text
        };

        cmd.Parameters.AddWithValue("@Origin", originPortId);
        cmd.Parameters.AddWithValue("@Dest", destinationPortId);

        var transitDays = new List<double>();
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            transitDays.Add(Convert.ToDouble(reader["TransitDays"]));
        }

        if (transitDays.Count == 0)
        {
            // fallback default (e.g., 14 days) with low confidence
            var fallbackDays = 14.0;
            return (departureDate.AddDays(fallbackDays), 0.35);
        }

        // compute weighted average (more recent records get higher weight)
        double weightSum = 0, weightedSum = 0;
        for (int i = 0; i < transitDays.Count; i++)
        {
            double weight = 1.0 / (i + 1); // recent rows first because query ORDER BY ActualDeparture DESC
            weightedSum += transitDays[i] * weight;
            weightSum += weight;
        }
        var avg = weightedSum / weightSum;

        // compute sample variance to estimate confidence
        double variance = 0;
        foreach (var t in transitDays) variance += (t - avg) * (t - avg);
        variance = variance / transitDays.Count;
        double stddev = Math.Sqrt(variance);

        // predict arrival with buffer = avg + (stddev * factor)
        double bufferFactor = 0.75; // tuneable
        double predictedDays = avg + stddev * bufferFactor;

        // confidence: inverse relation with stddev (clamped)
        double confidence = Math.Max(0.1, Math.Min(0.99, 1.0 / (1.0 + stddev / Math.Max(1.0, avg))));

        return (departureDate.AddDays(predictedDays), confidence);
    }
}

