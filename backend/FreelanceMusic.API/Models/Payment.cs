namespace FreelanceMusic.API.Models
{
    public class Payment
    {
        public int Id { get; set; }
        public int StudentId { get; set; }
        public string CardNumber { get; set; } = string.Empty;
        public string ExpirationDate { get; set; } = string.Empty;
        public bool IsValid { get; set; }
    }
}
