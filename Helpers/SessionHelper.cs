using Newtonsoft.Json;

namespace _2280600919_PhanNgocHien_Nhom8.Helpers
{
    public static class SessionHelper 
    {
        public static void SetObjectAsJson(this ISession session, string key, object value)
        {
            session.SetString(key, JsonConvert.SerializeObject(value));
        }

        public static T GetObjectFromJson<T>(this ISession session, string key)
        {
            var value = session.GetString(key);
            return value == null ? default(T)! : JsonConvert.DeserializeObject<T>(value)!; 
        }
    }
}
