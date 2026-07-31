using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using OmniWeigh.Core.Models;

namespace OmniWeigh.Desktop.Converters
{
    public class RoleVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is UserRole userRole && parameter is string requiredRoleString)
            {
                if (Enum.TryParse<UserRole>(requiredRoleString, true, out var requiredRole))
                {
                    // SUPER_ADMIN has access to specific menus, but normally higher roles have lower roles' permissions.
                    // Wait, the requirements state:
                    // SUPER_ADMIN: ONLY Users and Audit
                    // ADMIN: All
                    // USER: ONLY Accueil and Prise de poids.
                    // So we must do exact matching or specific logic based on the parameter.
                    // If parameter is "ADMIN", return Visible if role == ADMIN
                    // If parameter is "SUPER_ADMIN", return Visible if role == SUPER_ADMIN
                    // If parameter is "USER", return Visible if role == USER
                    // Or we can comma-separate: "ADMIN,SUPER_ADMIN"
                    
                    var allowedRoles = requiredRoleString.Split(',');
                    foreach (var roleStr in allowedRoles)
                    {
                        if (Enum.TryParse<UserRole>(roleStr.Trim(), true, out var allowedRole))
                        {
                            if (userRole == allowedRole)
                                return Visibility.Visible;
                        }
                    }
                }
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
