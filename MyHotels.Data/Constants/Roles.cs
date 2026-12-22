using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyHotels.Data.Constants;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Employee = "Employee";
    public const string Client = "Client";

    public const string Staff = $"{Admin},{Employee}";
}
