using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Donation.Data.Models;

public class TransactionProof
{
    [Key]
    public int ProofId { get; set; }

    public int TransactionId { get; set; }

    public byte[]? ProofImage { get; set; }

    public string? Note { get; set; }

    public DateTime UploadedAt { get; set; }

    public Transaction Transaction { get; set; } = null!;
}
