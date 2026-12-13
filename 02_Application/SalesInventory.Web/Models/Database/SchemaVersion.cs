using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class SchemaVersion
{
    public int VersionNumber { get; set; }

    public string VersionName { get; set; } = null!;

    public DateTime InstalledAt { get; set; }
}
