using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public class ProjectType
{
    [Key]
    public int ProjectTypeId { get; set; }

    public string TypeName { get; set; } = null!;

    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
