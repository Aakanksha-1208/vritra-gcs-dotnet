using System.ComponentModel.DataAnnotations;

namespace VritraGcsWeb.Models;

public class WpcComplianceRow
{
    public string CheckName { get; set; } = string.Empty;
    public string ValueText { get; set; } = string.Empty;
    public string Verdict { get; set; } = "PASS";
}

public class RadioToolboxViewModel
{
    [Range(6, 12)]
    public int SpreadingFactor { get; set; } = 9;

    [Range(125000, 500000)]
    public double BandwidthHz { get; set; } = 125000;

    [Range(1, 4)]
    public int CodingRate { get; set; } = 1;

    [Range(1, 255)]
    public int PayloadBytes { get; set; } = 55;

    [Range(4, 64)]
    public int PreambleSymbols { get; set; } = 8;

    public bool ExplicitHeader { get; set; } = true;
    public bool CrcEnabled { get; set; } = true;

    [Range(-10, 36)]
    public double TxPowerDbm { get; set; } = 14.0;

    [Range(-10, 30)]
    public double TxAntennaGainDbi { get; set; } = 2.15;

    [Range(-10, 30)]
    public double RxAntennaGainDbi { get; set; } = 5.0;

    [Range(1, 50000)]
    public double SlantRangeM { get; set; } = 1000.0;

    [Range(0, 5000)]
    public double CanSatAltM { get; set; } = 750.0;

    [Range(860, 875)]
    public double FrequencyMhz { get; set; } = 866.50;

    public double SymbolTimeMs { get; set; }
    public bool LdroRequired { get; set; }
    public double TimeOnAirMs { get; set; }
    public double BitrateBps { get; set; }
    public int MaxPacketsPerHourAt1Pct { get; set; }
    public double DutyCycleAt1HzPct { get; set; }
    public double FsplDb { get; set; }
    public double PredictedRxDbm { get; set; }
    public double LinkMarginDb { get; set; }
    public double RadioHorizonM { get; set; }
    public List<WpcComplianceRow> WpcChecks { get; set; } = new();
}
