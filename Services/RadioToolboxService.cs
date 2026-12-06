using VritraGcsWeb.Interfaces;
using VritraGcsWeb.Models;

namespace VritraGcsWeb.Services;

public class RadioToolboxService : IRadioCalculator
{
    private const double LoraSensDbm = -129.5;
    private const double MiscLossDb = 3.0;

    public RadioToolboxViewModel Compute(RadioToolboxViewModel m)
    {
        double tSym = Math.Pow(2.0, m.SpreadingFactor) / m.BandwidthHz;
        bool ldro = tSym > 0.016;
        int de = ldro ? 1 : 0;
        int ih = m.ExplicitHeader ? 0 : 1;
        int crc = m.CrcEnabled ? 1 : 0;

        double denom = 4.0 * (m.SpreadingFactor - 2 * de);
        double num = 8.0 * m.PayloadBytes - 4.0 * m.SpreadingFactor + 28.0 + 16.0 * crc - 20.0 * ih;
        double nPayload = 8.0 + Math.Max(Math.Ceiling(num / denom) * (m.CodingRate + 4), 0.0);
        double toaSec = ((m.PreambleSymbols + 4.25) * tSym) + (nPayload * tSym);

        m.SymbolTimeMs = Math.Round(tSym * 1000.0, 3);
        m.LdroRequired = ldro;
        m.TimeOnAirMs = Math.Round(toaSec * 1000.0, 2);
        m.BitrateBps = Math.Round(
            m.SpreadingFactor * (m.BandwidthHz / Math.Pow(2.0, m.SpreadingFactor)) * (4.0 / (4.0 + m.CodingRate)), 1);
        m.MaxPacketsPerHourAt1Pct = toaSec > 0 ? (int)Math.Floor(36.0 / toaSec) : 0;
        m.DutyCycleAt1HzPct = Math.Round(toaSec * 100.0, 2);

        double fspl = 20.0 * Math.Log10(Math.Max(m.SlantRangeM, 1.0) / 1000.0)
                    + 20.0 * Math.Log10(m.FrequencyMhz) + 32.44;
        m.FsplDb = Math.Round(fspl, 2);
        m.PredictedRxDbm = Math.Round(m.TxPowerDbm + m.TxAntennaGainDbi + m.RxAntennaGainDbi - fspl - MiscLossDb, 2);
        m.LinkMarginDb = Math.Round(m.PredictedRxDbm - LoraSensDbm, 2);
        m.RadioHorizonM = Math.Round(4120.0 * (Math.Sqrt(Math.Max(0, m.CanSatAltM)) + Math.Sqrt(2.0)), 0);

        double txW = Math.Pow(10.0, (m.TxPowerDbm - 30.0) / 10.0);
        double erpDbm = m.TxPowerDbm + m.TxAntennaGainDbi - 2.15;
        double erpW = Math.Pow(10.0, (erpDbm - 30.0) / 10.0);
        double bwKhz = m.BandwidthHz / 1000.0;
        double loMhz = m.FrequencyMhz - bwKhz / 2000.0;
        double hiMhz = m.FrequencyMhz + bwKhz / 2000.0;

        string bandVerdict = (loMhz >= 865.0 && hiMhz <= 867.0) ? "PASS"
                           : (loMhz >= 865.0 && hiMhz <= 868.0) ? "NOTE" : "FAIL";

        m.WpcChecks = new List<WpcComplianceRow>
        {
            new() { CheckName = "TX POWER (<= 1 W)", ValueText = $"{txW:F3} W ({m.TxPowerDbm:F1} dBm)", Verdict = txW <= 1.0001 ? "PASS" : "FAIL" },
            new() { CheckName = "ERP (<= 4 W)", ValueText = $"{erpW:F3} W ({erpDbm:F1} dBm)", Verdict = erpW <= 4.0001 ? "PASS" : "FAIL" },
            new() { CheckName = "CARRIER BW (<= 200 kHz)", ValueText = $"{bwKhz:F1} kHz", Verdict = bwKhz <= 200.0 ? "PASS" : "FAIL" },
            new() { CheckName = "OCCUPIED BAND (865-868 MHz)", ValueText = $"{loMhz:F3} to {hiMhz:F3} MHz", Verdict = bandVerdict }
        };

        return m;
    }
}
