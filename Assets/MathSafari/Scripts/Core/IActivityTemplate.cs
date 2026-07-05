using System;
using Newtonsoft.Json.Linq;

public interface IActivityTemplate {
    void Populate(JToken templateData, ActivityData activityMeta);
    event Action<int> OnComplete;
    void OnExit();
}
