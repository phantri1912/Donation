using System;
using System.Collections.Generic;

namespace CharityDonation.Data.Models;

public partial class TransactionProof
{
    public int ProofId { get; set; }

    public int TransactionId { get; set; }

    public byte[]? ProofImage { get; set; }

    public string? Note { get; set; }

    public DateTime UploadedAt { get; set; }

    public virtual Transaction Transaction { get; set; } = null!;
}
