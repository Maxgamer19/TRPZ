namespace EmailClient.Models;

public enum IncomingProtocol
{
    Pop3,
    Imap
}

public enum FolderType
{
    Inbox,
    Sent,
    Drafts,
    Spam,
    Trash,
    Custom
}

public enum Importance
{
    Low,
    Normal,
    High
}
