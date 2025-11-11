using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public class ProjectStatus
{
    [Key]
    public int ProjectStatusId { get; set; }

    public string StatusName { get; set; } = null!;

    public ICollection<Project> Projects { get; set; } = new List<Project>();
}
