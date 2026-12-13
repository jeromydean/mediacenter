using System.Windows;
using MediaCenter.Common.Models.Utilities;
using MediaCenter.UI;

namespace MediaCenter.Utilities.Views
{
  /// <summary>
  /// MovieViewerCore's AddEditUser: "Add User" or "Edit User", masked password fields, and its validation messages.
  /// </summary>
  public partial class AddEditUserWindow : MvcDialog
  {
    private const int MAX_LENGTH = 200;

    private readonly UserEdit _user;
    private bool _accepted;

    private AddEditUserWindow(Window owner, UserEdit user)
    {
      InitializeComponent();
      Prepare(owner, Root, Typography.TEXT_SCALE);

      _user = user;
      Title = user.Id > 0 ? "Edit User" : "Add User";
      UserIdBox.Text = user.Id > 0 ? user.Id.ToString() : string.Empty;
      LoginBox.Text = user.Login;
      DisplayNameBox.Text = user.DisplayName;
      PasswordBox.Password = user.Password;
      PasswordVerifyBox.Password = user.Password;
      LastUpdatedBox.Text = user.LastUpdateDate > DateTime.MinValue ? user.LastUpdateDate.ToString() : string.Empty;
    }

    /// <summary>
    /// Returns true when Save passed validation; the user's fields are then updated.
    /// </summary>
    public static bool Show(Window owner, UserEdit user)
    {
      var window = new AddEditUserWindow(owner, user);
      window.ShowDialog();

      return window._accepted;
    }

    internal static string Validate(UserEdit target, string displayName, string login, string password, string passwordVerify)
    {
      var errors = string.Empty;

      if (displayName.Length > MAX_LENGTH)
      {
        errors += Environment.NewLine + "Display Name too long.";
      }
      else
      {
        target.DisplayName = displayName.Trim();
      }

      if (login.Length > MAX_LENGTH)
      {
        errors += Environment.NewLine + "Login too long.";
      }
      else
      {
        target.Login = login.Trim();
      }

      if (password.Length > MAX_LENGTH)
      {
        errors += Environment.NewLine + "Password too long.";
      }
      else
      {
        var first = password.Trim();
        var second = passwordVerify.Trim();

        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(second))
        {
          errors += Environment.NewLine + "Password is empty.";
        }
        else if (first != second)
        {
          errors += Environment.NewLine + "Passwords don't match.";
        }
        else
        {
          target.Password = first;
        }
      }

      return errors;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
      // Validated on a copy so a failed or cancelled edit leaves the user as it was.
      var edited = new UserEdit { Id = _user.Id, DisplayName = _user.DisplayName, Login = _user.Login, Password = _user.Password, LastUpdateDate = _user.LastUpdateDate };
      var errors = Validate(edited, DisplayNameBox.Text, LoginBox.Text, PasswordBox.Password, PasswordVerifyBox.Password);

      if (!string.IsNullOrWhiteSpace(errors))
      {
        ShowMessage(errors);

        return;
      }

      _user.DisplayName = edited.DisplayName;
      _user.Login = edited.Login;
      _user.Password = edited.Password;
      _accepted = true;
      Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
      Close();
    }
  }
}
