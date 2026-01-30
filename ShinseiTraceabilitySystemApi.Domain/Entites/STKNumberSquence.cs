using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ShinseiTraceabilitySystemApi.Domain.Common;

[Table("stk_number_sequences")]
public class STKNumberSequence : BaseEntity<int>
{
    /// <summary>
    /// Tanggal sequence (reset setiap hari)
    /// </summary>
    [Required]
    public DateOnly SequenceDate { get; set; }

    /// <summary>
    /// Sequence terakhir yang sudah dipakai di tanggal tersebut
    /// </summary>
    [Required]
    public int LastSequence { get; set; }

}
