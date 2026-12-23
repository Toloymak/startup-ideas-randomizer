namespace Application.Dictionary;

[Flags]
public enum WordTypes
{
    None      = 0,
    Noun      = 1 << 0,
    Verb      = 1 << 1,
    Adjective = 1 << 2,
    All       = Noun | Verb | Adjective
}
