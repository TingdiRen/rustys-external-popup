using System.Runtime.Serialization;

namespace RustysExternalPopup.Core
{
    [DataContract]
    public sealed class PopupMessage
    {
        [DataMember(Name = "title")]
        public string Title { get; set; }

        [DataMember(Name = "message")]
        public string Message { get; set; }

        [DataMember(Name = "level")]
        public string Level { get; set; }

        [DataMember(Name = "id")]
        public string Id { get; set; }

        [DataMember(Name = "target")]
        public string Target { get; set; }
    }
}
