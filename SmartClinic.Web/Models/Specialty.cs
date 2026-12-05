using System.ComponentModel.DataAnnotations;


namespace SmartClinic.Web.Models
{
    // Medical specialty, seeded once and chosen by doctors from a list
    public class Specialty
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        // Arabic version of the name and description
        [Required]
        [MaxLength(100)]
        public string NameAr { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? DescriptionAr { get; set; }

        // Icon class name used in the UI
        [MaxLength(50)]
        public string? Icon { get; set; }

        // Parts of the 3D body that open this specialty (can be more than one)
        public BodyRegion BodyRegion { get; set; } = BodyRegion.General;

        // One specialty can have many doctors
        public ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();
    }
}