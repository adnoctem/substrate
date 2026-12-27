using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using AdNoctem.Substrate.IO;

namespace AdNoctem.Substrate.Interop;

/// <summary>OlAccountType. Unknown preserves an unrecognized provider value instead of inferring a behavior from it.</summary>
public enum OutlookAccountKind
{
    Unknown = -1,
    Exchange = 0,
    Imap = 1,
    Pop3 = 2,
    Http = 3,
    ExchangeActiveSync = 4,
    Other = 5,
}

/// <summary>Backing file shape of a store. None describes a store with no local file, such as Exchange in online mode.</summary>
public enum OutlookDataFileFormat
{
    None = 0,
    Pst = 1,
    Ost = 2,
    Other = 3,
}

/// <summary>Whether the profile store's identity and registration could be read. Unavailable never implies a local store.</summary>
public enum OutlookStoreAvailability
{
    Available = 0,
    Unavailable = 1,
}

/// <summary>
/// Where an account's delivery store came from. Account.DeliveryStore was added in Outlook 2010.
/// On Outlook 2007 the read fails for every account. If the direct store read fails, a unique profile record and store match
/// takes precedence over the default Inbox's store. A null delivery store stays unresolved.
/// </summary>
public enum OutlookDeliveryStoreSource
{
    Unresolved = 0,
    Account = 1,
    ProfileDefault = 2,

    /// <summary>Read from the account's record in the MAPI profile, where Outlook 2007 keeps it without reporting it.</summary>
    ProfileRecord = 3,
}

/// <summary>One account in the current profile and the store it delivers new mail into.</summary>
public sealed class OutlookAccountInfo
{
    public string DisplayName { get; }
    public string SmtpAddress { get; }
    public string UserName { get; }

    /// <summary>Raw OlAccountType, retained so an unmapped provider value stays reportable.</summary>
    public int AccountType { get; }
    public OutlookAccountKind Kind { get; }

    /// <summary>Provider label as Outlook's own account list names it, or the raw value when unmapped.</summary>
    public string KindName { get; }
    public string DeliveryStoreId { get; }
    public string DeliveryStoreName { get; }
    public string DeliveryFilePath { get; }

    /// <summary>Identifies the account, profile record or profile default as the source, or reports unresolved delivery.</summary>
    public OutlookDeliveryStoreSource DeliveryStoreSource { get; }
    public string DeliveryStoreSourceName { get; }

    /// <summary>
    /// Only the profile default is inferred. It can miss a per-account override when the account read fails
    /// and no profile record uniquely identifies a store.
    /// </summary>
    public bool IsDeliveryStoreInferred =>
        DeliveryStoreSource == OutlookDeliveryStoreSource.ProfileDefault;

    /// <summary>Provider errors and the reasons for missing or substituted delivery details.</summary>
    public string Evidence { get; }

    /// <summary>Folders mirror server state, so local removals can reach the server and other clients.</summary>
    public bool IsServerSynchronized =>
        Kind == OutlookAccountKind.Exchange
        || Kind == OutlookAccountKind.Imap
        || Kind == OutlookAccountKind.Http
        || Kind == OutlookAccountKind.ExchangeActiveSync;

    /// <summary>
    /// The provider can leave an item as a header-only stub. A file extension cannot establish this: Outlook 2007 backs an
    /// IMAP account with a PST, so the owning account is the only reliable signal that bodies may still be on the server.
    /// </summary>
    public bool MayDeferItemBodies =>
        Kind == OutlookAccountKind.Imap
        || Kind == OutlookAccountKind.Http
        || Kind == OutlookAccountKind.ExchangeActiveSync;

    internal OutlookAccountInfo(
        string displayName,
        string smtpAddress,
        string userName,
        int accountType,
        string deliveryStoreId,
        string deliveryStoreName,
        string deliveryFilePath,
        OutlookDeliveryStoreSource deliveryStoreSource,
        string evidence
    )
    {
        DisplayName = displayName;
        SmtpAddress = smtpAddress;
        UserName = userName;
        AccountType = accountType;
        Kind = Enum.IsDefined(typeof(OutlookAccountKind), accountType)
            ? (OutlookAccountKind)accountType
            : OutlookAccountKind.Unknown;
        KindName = Label(accountType);
        DeliveryStoreId = deliveryStoreId;
        DeliveryStoreName = deliveryStoreName;
        DeliveryFilePath = deliveryFilePath;
        DeliveryStoreSource = deliveryStoreSource;
        DeliveryStoreSourceName = deliveryStoreSource.ToString();
        Evidence = evidence;
    }

    private static string Label(int accountType)
    {
        switch (accountType)
        {
            case 0:
                return "Exchange";
            case 1:
                return "IMAP";
            case 2:
                return "POP3";
            case 3:
                return "HTTP";
            case 4:
                return "EAS";
            case 5:
                return "Other";
            default:
                return accountType < 0
                    ? "Unknown"
                    : "Type " + accountType.ToString(CultureInfo.InvariantCulture);
        }
    }
}

/// <summary>One data file or mailbox in the current profile, with the accounts that depend on it.</summary>
public sealed class OutlookStoreInfo
{
    public string DisplayName { get; }
    public string StoreId { get; }
    public string FilePath { get; }
    public OutlookDataFileFormat DataFileFormat { get; }

    /// <summary>Backing file shape as the Outlook data file dialog names it: PST, OST, None, or Other.</summary>
    public string DataFileFormatName { get; }

    /// <summary>Available when the store identity was readable; Unavailable when the provider refused the store.</summary>
    public OutlookStoreAvailability Availability { get; }

    /// <summary>False means callers must not treat the placeholder as a readable or local store.</summary>
    public bool IsAvailable => Availability == OutlookStoreAvailability.Available;

    /// <summary>Raw OlExchangeStoreType, or -1 when the provider did not report one.</summary>
    public int ExchangeStoreType { get; }
    public string ExchangeStoreName { get; }

    /// <summary>File length in bytes, or null when the file is absent or unreadable. Outlook holding it open does not prevent the read.</summary>
    public long? SizeBytes { get; }

    /// <summary>Account display names, including inferred deliveries. Correlated by StoreID because display names repeat.</summary>
    public IReadOnlyList<string> DeliveredFrom { get; }

    /// <summary>olNotExchange (3) is the only value that proves a store is not served by Exchange. An unreported type counts as Exchange-backed.</summary>
    public bool IsExchangeBacked => ExchangeStoreType != 3;

    /// <summary>Changes here can reach a server and other clients.</summary>
    public bool IsSynchronized { get; }

    /// <summary>Items here can be header-only stubs, so a transfer must verify each body first.</summary>
    public bool MayContainHeaderOnlyItems { get; }

    /// <summary>Why the store carries the classification above, including any provider error behind it.</summary>
    public string Evidence { get; }

    internal OutlookStoreInfo(
        string displayName,
        string storeId,
        string filePath,
        OutlookDataFileFormat dataFileFormat,
        OutlookStoreAvailability availability,
        int exchangeStoreType,
        string exchangeStoreName,
        long? sizeBytes,
        IReadOnlyList<string> deliveredFrom,
        bool isSynchronized,
        bool mayContainHeaderOnlyItems,
        string evidence
    )
    {
        DisplayName = displayName;
        StoreId = storeId;
        FilePath = filePath;
        DataFileFormat = dataFileFormat;
        DataFileFormatName = Label(dataFileFormat);
        Availability = availability;
        ExchangeStoreType = exchangeStoreType;
        ExchangeStoreName = exchangeStoreName;
        SizeBytes = sizeBytes;
        DeliveredFrom = deliveredFrom;
        IsSynchronized = isSynchronized;
        MayContainHeaderOnlyItems = mayContainHeaderOnlyItems;
        Evidence = evidence;
    }

    private static string Label(OutlookDataFileFormat format)
    {
        switch (format)
        {
            case OutlookDataFileFormat.Pst:
                return "PST";
            case OutlookDataFileFormat.Ost:
                return "OST";
            case OutlookDataFileFormat.None:
                return "None";
            default:
                return "Other";
        }
    }
}

/// <summary>Accounts and stores of one profile, read together so each store can state what depends on it.</summary>
public sealed class OutlookProfileInventory
{
    public IReadOnlyList<OutlookAccountInfo> Accounts { get; }
    public IReadOnlyList<OutlookStoreInfo> Stores { get; }

    internal OutlookProfileInventory(
        IReadOnlyList<OutlookAccountInfo> accounts,
        IReadOnlyList<OutlookStoreInfo> stores
    )
    {
        Accounts = accounts;
        Stores = stores;
    }
}

public sealed partial class OutlookManager
{
    private const int NotExchange = 3;

    /// <summary>olFolderInbox. The default Inbox belongs to the store new mail is delivered into.</summary>
    private const int DefaultInboxFolder = 6;

    private static readonly Dictionary<int, string> ExchangeStoreTypeNames = new Dictionary<
        int,
        string
    >
    {
        { 0, "PrimaryMailbox" },
        { 1, "Mailbox" },
        { 2, "PublicFolders" },
        { 3, "NotExchange" },
        { 4, "AdditionalMailbox" },
    };

    /// <summary>
    /// Reads every account and data file of the connected profile without enumerating a folder or touching an item. The
    /// default Inbox is obtained to identify the profile's delivery store and is not read any further. Standard folder
    /// identity is unavailable for Exchange and OST stores below Outlook 2010; this stays readable where it is not.
    /// </summary>
    /// <returns>Plain records. No COM reference is retained and the namespace stays borrowed.</returns>
    public OutlookProfileInventory GetProfileInventory(
        object session,
        CancellationToken cancellationToken = default
    )
    {
        if (session == null)
            throw new ArgumentNullException(nameof(session));

        var stores = ReadStores(session, cancellationToken);
        var fallback = ReadDefaultDelivery(session, stores);
        var records = ReadProfileRecords(session);
        var accounts = ReadAccounts(session, fallback, records, stores, cancellationToken);

        return new OutlookProfileInventory(accounts, Classify(stores, accounts));
    }

    private sealed class StoreFacts
    {
        internal string DisplayName = "";
        internal string StoreId = "";
        internal string FilePath = "";
        internal int ExchangeStoreType = -1;
        internal string Evidence = "";
        internal bool Available = true;
    }

    /// <summary>Default Inbox store used when the account read fails and no profile record uniquely identifies a store.</summary>
    private sealed class DeliveryFacts
    {
        internal string StoreId = "";
        internal string DisplayName = "";
        internal string FilePath = "";
        internal string Evidence = "";

        internal bool IsKnown
        {
            get { return !string.IsNullOrEmpty(StoreId); }
        }
    }

    /// <summary>
    /// Resolves the profile's default delivery store through the Inbox it owns. MAPIFolder.StoreID has been readable since
    /// Outlook 2000, so this answers on every client the fleet runs, including those with no Account.DeliveryStore.
    /// </summary>
    private static DeliveryFacts ReadDefaultDelivery(object session, List<StoreFacts> stores)
    {
        var facts = new DeliveryFacts();
        object? inbox = null;

        try
        {
            inbox = OutlookDispatch.Require(
                OutlookDispatch.Call(session, "GetDefaultFolder", DefaultInboxFolder)
            );
            facts.StoreId = OutlookDispatch.Text(inbox, "StoreID");
        }
        catch (Exception error)
        {
            facts.StoreId = "";
            facts.Evidence = "The profile default delivery store is unavailable: " + error.Message;

            return facts;
        }
        finally
        {
            OutlookDispatch.Release(inbox);
        }

        // Name and path come from the store list, which is already read: a folder cannot
        // reach Store.FilePath below Outlook 2010, and the identity is the StoreID anyway.
        var match = stores.FirstOrDefault(store =>
            OutlookDispatch.Equal(store.StoreId, facts.StoreId)
        );

        if (match == null)
            facts.Evidence =
                "The profile default delivery store is not among the profile's own stores.";
        else
        {
            facts.DisplayName = match.DisplayName;
            facts.FilePath = match.FilePath;
        }

        return facts;
    }

    /// <summary>
    /// The account records of the connected profile. Namespace.CurrentProfileName is readable on every client the fleet
    /// runs. Read the records once so accounts with a failed delivery store read can still use their own overrides.
    /// </summary>
    private static OutlookProfileRecords ReadProfileRecords(object session)
    {
        string profileName;

        try
        {
            profileName = OutlookDispatch.Text(session, "CurrentProfileName");
        }
        catch (Exception error)
        {
            return OutlookProfileRecords.Empty(
                "The current profile name is unavailable: " + error.Message
            );
        }

        return OutlookProfileRecords.Read(profileName);
    }

    private static List<StoreFacts> ReadStores(object session, CancellationToken cancellationToken)
    {
        var result = new List<StoreFacts>();
        var stores = OutlookDispatch.Require(OutlookDispatch.Get(session, "Stores"));

        try
        {
            var count = OutlookDispatch.Count(stores);

            for (var index = 1; index <= count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                object? store = null;

                try
                {
                    store = OutlookDispatch.Require(OutlookDispatch.Call(stores, "Item", index));
                    result.Add(ReadStore(store));
                }
                catch (Exception error) when (!(error is OperationCanceledException))
                {
                    result.Add(UnavailableStore(index, error));
                }
                finally
                {
                    OutlookDispatch.Release(store);
                }
            }
        }
        finally
        {
            OutlookDispatch.Release(stores);
        }

        return result;
    }

    private static StoreFacts UnavailableStore(int index, Exception error) =>
        new StoreFacts
        {
            Evidence =
                "Store at profile index "
                + index.ToString(CultureInfo.InvariantCulture)
                + " is unavailable: "
                + error.Message,
            Available = false,
        };

    private static StoreFacts ReadStore(object store)
    {
        var facts = new StoreFacts();

        try
        {
            facts.DisplayName = OutlookDispatch.Text(store, "DisplayName");
        }
        catch (Exception error)
        {
            facts.Available = false;
            facts.Evidence = Append(facts.Evidence, "DisplayName is unavailable: " + error.Message);
        }

        try
        {
            facts.StoreId = OutlookDispatch.Text(store, "StoreID");
        }
        catch (Exception error)
        {
            facts.Available = false;
            facts.Evidence = Append(facts.Evidence, "StoreID is unavailable: " + error.Message);
        }

        // A provider may expose neither a file path nor an Exchange classification.
        // Record what failed; never substitute a value that would read as local.
        try
        {
            facts.FilePath = OutlookDispatch.Text(store, "FilePath");
        }
        catch (Exception error)
        {
            facts.Evidence = Append(facts.Evidence, "FilePath is unavailable: " + error.Message);
        }

        try
        {
            var value = OutlookDispatch.Get(store, "ExchangeStoreType");
            facts.ExchangeStoreType =
                value == null ? -1 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error)
        {
            facts.Evidence = Append(
                facts.Evidence,
                "ExchangeStoreType is unavailable: " + error.Message
            );
        }

        return facts;
    }

    private static List<OutlookAccountInfo> ReadAccounts(
        object session,
        DeliveryFacts fallback,
        OutlookProfileRecords records,
        List<StoreFacts> stores,
        CancellationToken cancellationToken
    )
    {
        var result = new List<OutlookAccountInfo>();
        var accounts = OutlookDispatch.Require(OutlookDispatch.Get(session, "Accounts"));

        try
        {
            var count = OutlookDispatch.Count(accounts);

            for (var index = 1; index <= count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                object? account = null;

                try
                {
                    account = OutlookDispatch.Require(
                        OutlookDispatch.Call(accounts, "Item", index)
                    );
                    result.Add(ReadAccount(account, fallback, records, stores));
                }
                catch (Exception error) when (!(error is OperationCanceledException))
                {
                    result.Add(UnavailableAccount(index, error));
                }
                finally
                {
                    OutlookDispatch.Release(account);
                }
            }
        }
        finally
        {
            OutlookDispatch.Release(accounts);
        }

        return result;
    }

    private static OutlookAccountInfo UnavailableAccount(int index, Exception error) =>
        new OutlookAccountInfo(
            "",
            "",
            "",
            -1,
            "",
            "",
            "",
            OutlookDeliveryStoreSource.Unresolved,
            "Account at profile index "
                + index.ToString(CultureInfo.InvariantCulture)
                + " is unavailable: "
                + error.Message
        );

    private static OutlookAccountInfo ReadAccount(
        object account,
        DeliveryFacts fallback,
        OutlookProfileRecords records,
        List<StoreFacts> stores
    )
    {
        var displayName = "";
        var evidence = "";

        try
        {
            displayName = OutlookDispatch.Text(account, "DisplayName");
        }
        catch (Exception error)
        {
            evidence = Append(evidence, "DisplayName is unavailable: " + error.Message);
        }

        var accountType = -1;

        try
        {
            var value = OutlookDispatch.Get(account, "AccountType");
            accountType = value == null ? -1 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        catch (Exception error)
        {
            evidence = Append(evidence, "AccountType is unavailable: " + error.Message);
        }

        // SmtpAddress is absent on some Outlook 2007 account providers; UserName is not.
        var smtpAddress = "";

        try
        {
            smtpAddress = OutlookDispatch.Text(account, "SmtpAddress");
        }
        catch (Exception error)
        {
            evidence = Append(evidence, "SmtpAddress is unavailable: " + error.Message);
        }

        var userName = "";

        try
        {
            userName = OutlookDispatch.Text(account, "UserName");
        }
        catch (Exception error)
        {
            evidence = Append(evidence, "UserName is unavailable: " + error.Message);
        }

        var deliveryStoreId = "";
        var deliveryStoreName = "";
        var deliveryFilePath = "";
        var deliverySource = OutlookDeliveryStoreSource.Unresolved;
        object? deliveryStore = null;

        try
        {
            deliveryStore = OutlookDispatch.Get(account, "DeliveryStore");

            if (deliveryStore == null)
                evidence = Append(evidence, "The account reports no delivery store.");
            else
            {
                deliveryStoreId = OutlookDispatch.Text(deliveryStore, "StoreID");
                deliveryStoreName = OutlookDispatch.Text(deliveryStore, "DisplayName");
                deliverySource = OutlookDeliveryStoreSource.Account;

                try
                {
                    deliveryFilePath = OutlookDispatch.Text(deliveryStore, "FilePath");
                }
                catch (Exception error)
                {
                    evidence = Append(
                        evidence,
                        "Delivery store FilePath is unavailable: " + error.Message
                    );
                }
            }
        }
        catch (Exception error)
        {
            evidence = Append(evidence, "DeliveryStore is unavailable: " + error.Message);

            // A partial read establishes nothing. Below Outlook 2010 the property does not
            // exist at all, and reporting an empty field there hid POP accounts delivering
            // into an Exchange mailbox behind a store nobody could name.
            deliveryStoreId = "";
            deliveryStoreName = "";
            deliveryFilePath = "";
            deliverySource = OutlookDeliveryStoreSource.Unresolved;

            // The profile keeps each account's delivery store as its StoreID. Only an exact match with one of the
            // profile's own data files is taken; anything else falls back to the default, as before.
            var recorded = records.DeliveryEntryId(displayName);
            var recordedStores =
                recorded == null
                    ? new List<StoreFacts>()
                    : stores
                        .Where(store => OutlookDispatch.Equal(store.StoreId, recorded))
                        .ToList();

            if (recordedStores.Count == 1)
            {
                deliveryStoreId = recordedStores[0].StoreId;
                deliveryStoreName = recordedStores[0].DisplayName;
                deliveryFilePath = recordedStores[0].FilePath;
                deliverySource = OutlookDeliveryStoreSource.ProfileRecord;
                evidence = Append(
                    evidence,
                    "Delivery is read from the profile's record for this account."
                );
            }
            else if (recordedStores.Count > 1)
                evidence = Append(
                    evidence,
                    "The recorded delivery store ID matches more than one data file in the profile."
                );
            else if (recorded != null)
                evidence = Append(
                    evidence,
                    "The profile records a delivery store that is not among the profile's data files."
                );

            var isRecorded = deliverySource == OutlookDeliveryStoreSource.ProfileRecord;

            if (!isRecorded && fallback.IsKnown)
            {
                deliveryStoreId = fallback.StoreId;
                deliveryStoreName = fallback.DisplayName;
                deliveryFilePath = fallback.FilePath;
                deliverySource = OutlookDeliveryStoreSource.ProfileDefault;
                evidence = Append(
                    evidence,
                    "Delivery is taken from the profile default store '"
                        + fallback.DisplayName
                        + "'; this client cannot report a per-account override."
                );

                if (!string.IsNullOrEmpty(records.Evidence))
                    evidence = Append(evidence, records.Evidence);
            }
            else if (!isRecorded && !string.IsNullOrEmpty(fallback.Evidence))
                evidence = Append(evidence, fallback.Evidence);
        }
        finally
        {
            OutlookDispatch.Release(deliveryStore);
        }

        return new OutlookAccountInfo(
            displayName,
            smtpAddress,
            userName,
            accountType,
            deliveryStoreId,
            deliveryStoreName,
            deliveryFilePath,
            deliverySource,
            evidence
        );
    }

    private static List<OutlookStoreInfo> Classify(
        List<StoreFacts> stores,
        List<OutlookAccountInfo> accounts
    )
    {
        var result = new List<OutlookStoreInfo>(stores.Count);

        foreach (var facts in stores)
        {
            // StoreID is the identity. Two data files can share a display name.
            var delivering = string.IsNullOrEmpty(facts.StoreId)
                ? new List<OutlookAccountInfo>()
                : accounts
                    .Where(account => OutlookDispatch.Equal(account.DeliveryStoreId, facts.StoreId))
                    .ToList();

            var format = FormatOf(facts.FilePath);
            var exchangeBacked = facts.Available && facts.ExchangeStoreType != NotExchange;
            var synchronizing = facts.Available
                ? delivering.FirstOrDefault(account => account.IsServerSynchronized)
                : null;
            var deferring = facts.Available
                ? delivering.FirstOrDefault(account => account.MayDeferItemBodies)
                : null;
            var evidence = facts.Evidence;
            var availability = facts.Available
                ? OutlookStoreAvailability.Available
                : OutlookStoreAvailability.Unavailable;

            if (!facts.Available)
                evidence = Append(
                    evidence,
                    "Store availability is unknown; do not treat the placeholder as a readable or local store."
                );
            else
            {
                if (facts.ExchangeStoreType < 0)
                    evidence = Append(
                        evidence,
                        "No Exchange store type was reported; the store is treated as server-backed."
                    );
                else if (exchangeBacked)
                    evidence = Append(
                        evidence,
                        "Exchange-backed store (" + NameOf(facts.ExchangeStoreType) + ")."
                    );

                if (format == OutlookDataFileFormat.Ost)
                    evidence = Append(
                        evidence,
                        "Offline data file: its contents are a cache of server state."
                    );

                if (synchronizing != null)
                    evidence = Append(
                        evidence,
                        "Delivery target of the "
                            + synchronizing.KindName
                            + " account '"
                            + synchronizing.DisplayName
                            + "'."
                    );

                if (delivering.Any(account => account.IsDeliveryStoreInferred))
                    evidence = Append(
                        evidence,
                        "Delivery is taken from the profile default for at least one account. An inferred destination can miss a per-account override."
                    );

                if (!exchangeBacked && format != OutlookDataFileFormat.Ost && synchronizing == null)
                    evidence = Append(
                        evidence,
                        "Local data file with no account that synchronizes to a server."
                    );
            }

            result.Add(
                new OutlookStoreInfo(
                    facts.DisplayName,
                    facts.StoreId,
                    facts.FilePath,
                    format,
                    availability,
                    facts.ExchangeStoreType,
                    NameOf(facts.ExchangeStoreType),
                    facts.Available ? SizeOf(facts.FilePath) : null,
                    delivering.Select(account => account.DisplayName).ToList(),
                    facts.Available
                        && (
                            format == OutlookDataFileFormat.Ost
                            || exchangeBacked
                            || synchronizing != null
                        ),
                    facts.Available && (format == OutlookDataFileFormat.Ost || deferring != null),
                    evidence
                )
            );
        }

        return result;
    }

    private static string NameOf(int exchangeStoreType)
    {
        string name;

        if (ExchangeStoreTypeNames.TryGetValue(exchangeStoreType, out name))
            return name;

        return exchangeStoreType < 0
            ? "Unknown"
            : "Type " + exchangeStoreType.ToString(CultureInfo.InvariantCulture);
    }

    private static OutlookDataFileFormat FormatOf(string path)
    {
        if (string.IsNullOrEmpty(path))
            return OutlookDataFileFormat.None;

        var extension = System.IO.Path.GetExtension(path);

        if (OutlookDispatch.Equal(extension, ".pst"))
            return OutlookDataFileFormat.Pst;

        return OutlookDispatch.Equal(extension, ".ost")
            ? OutlookDataFileFormat.Ost
            : OutlookDataFileFormat.Other;
    }

    private static long? SizeOf(string path)
    {
        if (string.IsNullOrEmpty(path))
            return null;

        // Size is a convenience, never a precondition. Outlook holding the file
        // open does not block a length read; an unreadable path reports none.
        try
        {
            var file = new FileInfo(FileSystemPath.Parse(path).ExpandLongName().Value);

            return file.Exists ? file.Length : (long?)null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string Append(string evidence, string addition) =>
        string.IsNullOrEmpty(evidence) ? addition : evidence + " " + addition;
}
