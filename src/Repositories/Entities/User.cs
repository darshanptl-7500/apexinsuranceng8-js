using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Apex.Repositories.Entities
{
    /// <summary>
    /// Maps to dbo.Users. Intentionally does not inherit BaseEntity (Guid Id drift vs INT UserId).
    /// </summary>
    [Table("Users")]
    public class User
    {
        [Key]
        [Column("UserId")]
        public int UserId { get; set; }

        public string UserName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public string Salt { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }

        [Column("LastLoginDate")]
        public DateTime? LastLoginAt { get; set; }

        [Column("CreatedDate")]
        public DateTime CreatedAt { get; set; }

        [Column("ModifiedDate")]
        public DateTime? ModifiedAt { get; set; }

        [NotMapped]
        public virtual ICollection<Role> Roles { get; set; }
    }
}
