using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class ProjectType
{
    public int ProjectTypeId { get; set; }

    public string TypeName { get; set; } = null!;

    public virtual ICollection<Project> Projects { get; set; } = new List<Project>();
}
