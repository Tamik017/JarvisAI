using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Jarvis.Models
{
    public class CommandRecord
    {
        public long Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string AudioText { get; set; } = string.Empty;
        public string ToolName { get; set; } = string.Empty;
        public string? ToolArgs { get; set; }                // JSON-строка
        public string? Result { get; set; }
        public string Status { get; set; } = string.Empty;   // success / error / pending
        public string? ErrorMessage { get; set; }
    }
}
