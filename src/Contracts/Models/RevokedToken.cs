using System;
using System.Collections.Generic;
using System.Text;

namespace BachelorProduct.Contracts.Models
{
    public class RevokedToken
    {
        public string Id { get; set; } = "";
        public DateTime ExpiresAt { get; set; }
    }
}
