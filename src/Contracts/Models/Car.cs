using System;
using System.Collections.Generic;
using System.Text;

namespace BachelorProduct.Contracts.Models
{
    public class Car
    {
        public int Id { get; set; }
        public  string? Manufacturer { get; set; }
        public  string? Name { get; set; }
        public int Price { get; set; }
        public int Year { get; set; }
    }
}
