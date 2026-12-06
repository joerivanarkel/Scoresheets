using System.Text.Json.Serialization;

namespace Scoresheets.Core.Models;

/// <summary>Source-generated JSON (trim/AOT-safe) for saving sessions, shared by the app and the website.</summary>
[JsonSerializable(typeof(Session))]
public partial class ScoresheetsJsonContext : JsonSerializerContext;
