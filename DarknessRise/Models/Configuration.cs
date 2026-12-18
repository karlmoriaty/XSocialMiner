// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
using System.ComponentModel.DataAnnotations;

namespace DarknessRise.Models;

public class Configuration
{
    [Key]
    public int Id { get; set; }

    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
