using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace OKX.Cosmos.Shared.Models;

public abstract class CandleBase
{
    public int MarketId { get; set; }
    
    public DateTime Ts { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Open { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? High { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Low { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Close { get; set; }
    
    [Column(TypeName = "decimal(38,12)")]
    public decimal? Volume { get; set; }
    
    public int? TradesCount { get; set; }
    
    // Navigation property
    public virtual Market Market { get; set; } = null!;
}

public class Candle1m : CandleBase
{
}

public class Candle5m : CandleBase
{
}

public class Candle1h : CandleBase
{
}