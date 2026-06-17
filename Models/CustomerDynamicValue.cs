using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AODAI004.Models;

public class CustomerDynamicValue
{
    [Key]
    public long ValueID { get; set; }

    public int CustomerID { get; set; }

    public int ColumnID { get; set; }

    [MaxLength(500)]
    public string? ColumnValue { get; set; }

    [ForeignKey("CustomerID")]
    public virtual Customer? Customer { get; set; }

    [ForeignKey("ColumnID")]
    public virtual CustomerDynamicColumn? Column { get; set; }
}