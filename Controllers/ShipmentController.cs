using Microsoft.AspNetCore.Mvc;

namespace Shipping.Controllers
{


    public class ShipmentsController : ControllerBase
    {
        private readonly ShipmentService _service;

        public ShipmentsController(ShipmentService service)
        {
            _service = service;
        }

        [HttpPost]
        public IActionResult Create([FromBody] CreateShipmentDto dto)
        {
            var id = _service.CreateShipment(dto.ShipmentRef, dto.CustomerId, dto.OriginPortId, dto.DestinationPortId, dto.EstimatedDeparture, dto.EstimatedArrival, dto.Notes);
            return CreatedAtAction(nameof(Get), new { id }, new { shipmentId = id });
        }

        [HttpGet("{id}")]
        public IActionResult Get(int id)
        {
            // For brevity: call stored proc sp_GetShipmentById using DataReader and return combined object
            // Implement similar to previous ADO.NET patterns (not fully expanded here)
            return Ok(new { message = "Implement retrieval using sp_GetShipmentById" });
        }

        [HttpPost("{id}/status")]
        public IActionResult UpdateStatus(int id, [FromBody] UpdateStatusDto dto)
        {
            _service.UpdateShipmentStatus(id, dto.Status, dto.UpdatedBy, dto.Remarks);
            return Ok(new { message = "Status updated" });
        }

        [HttpGet("{id}/eta")]
        public IActionResult Eta(int id)
        {
            // In real: fetch shipment row, get origin/destination and departure date
            // For demo assume we fetched these values:
            int originPortId = 1;
            int destinationPortId = 2;
            DateTime departure = DateTime.UtcNow; // replace with actual

            var (predictedArrival, confidence) = _service.PredictEta(originPortId, destinationPortId, departure);
            return Ok(new { predictedArrival, confidence, basis = "historical-transit-average" });
        }
    }

    public class CreateShipmentDto
    {
        public string ShipmentRef { get; set; }
        public int CustomerId { get; set; }
        public int OriginPortId { get; set; }
        public int DestinationPortId { get; set; }
        public DateTime? EstimatedDeparture { get; set; }
        public DateTime? EstimatedArrival { get; set; }
        public string Notes { get; set; }
    }

    public class UpdateStatusDto
    {
        public string Status { get; set; }
        public string UpdatedBy { get; set; }
        public string Remarks { get; set; }
    }
}