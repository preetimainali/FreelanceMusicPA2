namespace FreelanceMusic.API.Models
{
    public class Teacher
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Instrument { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string Contact { get; set; } = string.Empty;
        public decimal Rate { get; set; }
        public decimal? CustomRate { get; set; }
    }
}
