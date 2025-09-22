using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace zbeubarium_app.Models;

public sealed class SensorReading
{
    public double Temperature { get; set; }   // °C
    public double Humidity { get; set; }      // %
    public double Light { get; set; }         // lux ou raw
    public bool PumpOn { get; set; }
    public bool FanOn { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}