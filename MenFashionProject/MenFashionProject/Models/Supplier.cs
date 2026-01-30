using System;
using System.Collections.Generic;

namespace MenFashionProject.Models;

public partial class Supplier
{
    public int SupplierId { get; set; }
    public string SupplierName { get; set; } = null!;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool? Status { get; set; }

    // Quan hệ với bảng Product
    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}