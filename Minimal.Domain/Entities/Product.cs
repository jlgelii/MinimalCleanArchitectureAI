using Minimal.Domain.Common;

namespace Minimal.Domain.Entities
{
    public class Product : BaseEntities
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
    }
}
