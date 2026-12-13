namespace MediaCenter.Common.Models.Utilities
{
  public sealed class UserEdit
  {
    public long Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public DateTime LastUpdateDate { get; set; }
  }
}
