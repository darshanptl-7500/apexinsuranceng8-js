using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Apex.Repositories.Entities
{
    [Table("Roles")]
    public class Role
    {
        [Key]
        [Column("RoleId")]
        public int RoleId { get; set; }

        [Column("RoleCode")]
        public string Code { get; set; }

        [Column("RoleName")]
        public string Name { get; set; }

        public string Description { get; set; }

        [NotMapped]
        public virtual ICollection<User> Users { get; set; }

        [NotMapped]
        public virtual ICollection<Permission> Permissions { get; set; }
    }
}
