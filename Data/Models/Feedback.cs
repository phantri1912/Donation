using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Donation.Data.Models;

public class Feedback
{
    [Key]
    public int FeedbackId { get; set; }
    public int UserId { get; set; }
    public int ProjectId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(UserId))]
    public UserAccount User { get; set; } = null!;
    [ForeignKey(nameof(ProjectId))]
    public Project Project { get; set; } = null!;
}
