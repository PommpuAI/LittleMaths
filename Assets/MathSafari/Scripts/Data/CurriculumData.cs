using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

[Serializable]
public class CurriculumRoot {
    public CurriculumData curriculum;
}

[Serializable]
public class CurriculumData {
    public string id;
    public string title;
    public string targetAge;
    public string version;
    public int totalUnits;
    public int totalActivities;
    public List<UnitData> units;
}

[Serializable]
public class UnitData {
    public string unitId;
    public string unitTitle;
    public int unitOrder;
    public UnlockRequirement unlockRequirement;
    public string theme;
    public int totalActivities;
    public List<ActivityData> activities;
}

[Serializable]
public class UnlockRequirement {
    public string unitId;
    public int minStars;
}

[Serializable]
public class ActivityData {
    public string activityId;
    public int activityOrder;
    public string title;
    public string templateType;
    public int starsRequired;
    public int starsAvailable;
    public AudioData audio;
    [JsonExtensionData]
    public Dictionary<string, Newtonsoft.Json.Linq.JToken> extraFields;
}

[Serializable]
public class AudioData {
    public string narration;
    public string bgMusic;
    public string sfxSuccess;
    public string sfxFail;
}

public enum TemplateType {
    NUMBER_INTRO,
    COUNT_AND_TAP,
    MATCH_NUMBER_TO_GROUP,
    COMPARE_GROUPS,
    QUIZ_MULTIPLE_CHOICE,
    DRAG_TO_COUNT,
    NUMBER_ORDER,
    FILL_IN_THE_BLANK,
    SHAPE_INTRO,
    IDENTIFY_SHAPE,
    SORT_AND_CLASSIFY,
    ADDITION_VISUAL,
    NUMBER_LINE
}

// --- Template-specific data classes ---

[Serializable]
public class NumberIntroData {
    public int number;
    public string numberWord;
    public string character;
    public string characterSprite;
    public List<ObjectEntry> objects;
    public string funFact;
    public string backgroundColor;
}

[Serializable]
public class ObjectEntry {
    public string sprite;
    public string label;
}

[Serializable]
public class CountAndTapData {
    public string question;
    public string questionAudio;
    public int correctCount;
    public List<TapObject> objects;
    public List<string> distractors;
    public bool countOnTap;
    public string successVO;   // spoken on correct answer before the reward screen (e.g. "3 giraffes!")
    public string feedbackCorrect;
    public string feedbackWrong;
    public string backgroundColor;
}

[Serializable]
public class TapObject {
    public string sprite;
    public bool isTappable;
    public string id;
}

[Serializable]
public class MatchNumberToGroupData {
    public string question;
    public string questionAudio;
    public List<MatchPair> pairs;
    public string backgroundColor;
}

[Serializable]
public class MatchPair {
    public int number;
    public List<string> groupSprites;
}

[Serializable]
public class CompareGroupsData {
    public string question;
    public string questionAudio;
    public GroupEntry groupA;
    public GroupEntry groupB;
    public string correctAnswer;
    public string concept;
    public string backgroundColor;
}

[Serializable]
public class GroupEntry {
    public List<string> sprites;
    public int count;
}

[Serializable]
public class QuizMultipleChoiceData {
    public List<QuizQuestion> questions;
    public int passScore;
    public string backgroundColor;
}

[Serializable]
public class QuizQuestion {
    public string questionId;
    public string questionText;
    public string questionAudio;
    public List<string> questionSprites;
    public List<string> options;
    public int correctIndex;
}

[Serializable]
public class DragToCountData {
    public string question;
    public string questionAudio;
    public int targetCount;
    public string draggableSprite;
    public TargetZone targetZone;
    public string feedbackCorrect;
    public string feedbackWrong;
    public string backgroundColor;
}

[Serializable]
public class TargetZone {
    public string sprite;
    public int slots;
}

[Serializable]
public class NumberOrderData {
    public string question;
    public string questionAudio;
    public string type;
    public List<int> numbers;
    public List<string> sprites;
    public string backgroundColor;
}

[Serializable]
public class FillInTheBlankData {
    public string question;
    public string questionAudio;
    public List<int?> sequence;
    public int correctAnswer;
    public List<string> options;
    public bool displaySprites;
    public Dictionary<string, string> spriteMap;
    public string backgroundColor;
}

[Serializable]
public class ShapeIntroData {
    public List<ShapeEntry> shapes;
    public string backgroundColor;
}

[Serializable]
public class ShapeEntry {
    public string name;
    public int sides;
    public string sprite;
    public string realWorldExample;
    public string color;
    public string description;
}

[Serializable]
public class IdentifyShapeData {
    public string question;
    public string questionAudio;
    public string targetShape;
    public List<ShapeItem> shapesToShow;
    public string backgroundColor;
}

[Serializable]
public class ShapeItem {
    public string type;
    public string sprite;
    public bool isTarget;
}

[Serializable]
public class SortAndClassifyData {
    public string question;
    public string questionAudio;
    public List<SortBucket> buckets;
    public List<SortItem> items;
    public string backgroundColor;
}

[Serializable]
public class SortBucket {
    public string id;
    public string label;
    public string sprite;
    public string acceptType;
}

[Serializable]
public class SortItem {
    public string id;
    public string type;
    public string sprite;
}

[Serializable]
public class AdditionVisualData {
    public string question;
    public string questionAudio;
    public GroupVisual groupA;
    public GroupVisual groupB;
    public int correctAnswer;
    public List<string> options;
    public bool showEquation;
    public string equation;
    public string backgroundColor;
}

[Serializable]
public class GroupVisual {
    public int count;
    public string sprite;
}

[Serializable]
public class NumberLineData {
    public string question;
    public string questionAudio;
    public int lineStart;
    public int lineEnd;
    public int startPosition;
    public int hops;
    public int correctAnswer;
    public string hopperSprite;
    public string backgroundColor;
}
