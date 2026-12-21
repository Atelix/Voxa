/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

/** Where the voting period is for a meeting. */
export enum VotingPhase {
  NotYetOpen = "NotYetOpen",
  Advance = "Advance",
  Meeting = "Meeting",
  Ended = "Ended",
}

/** How an item ended. Elections and proposals use different values. */
export enum ResultOutcome {
  NoVotes = "NoVotes",
  Adopted = "Adopted",
  Rejected = "Rejected",
  Elected = "Elected",
  NoMajority = "NoMajority",
  Tie = "Tie",
}

export enum OptionRole {
  For = "For",
  Against = "Against",
  Abstain = "Abstain",
  Candidate = "Candidate",
  Blank = "Blank",
}

export enum MinorVoting {
  Guardian = "Guardian",
  Self = "Self",
  None = "None",
}

export enum MeetingStatus {
  Draft = "Draft",
  Ready = "Ready",
  Archived = "Archived",
}

export enum MeetingKind {
  Annual = "Annual",
  Extra = "Extra",
}

export enum MajorityRule {
  Absolute = "Absolute",
  TwoThirds = "TwoThirds",
}

export enum MailDelivery {
  None = "None",
  Sent = "Sent",
  Deferred = "Deferred",
  Delivered = "Delivered",
  Failed = "Failed",
}

/** How a reset code reaches the member. */
export enum CodeResetMethod {
  Mail = "Mail",
  Paper = "Paper",
}

/** An item from the voter's point of view. */
export enum BallotItemStatus {
  Pending = "Pending",
  Open = "Open",
  Voted = "Voted",
  Closed = "Closed",
}

export enum AgendaItemState {
  Pending = "Pending",
  Open = "Open",
  Closed = "Closed",
}

export enum AgendaItemKind {
  Proposal = "Proposal",
  Election = "Election",
}

export interface AdminSessionModel {
  signedIn: boolean;
  /** Mail goes to the in-memory test mailbox instead of Mailgun; demo data may be loaded. */
  trialMode: boolean;
}

export interface AgendaItemModel {
  /** @format uuid */
  id: string;
  /** @format int32 */
  position: number;
  title: string;
  description: string | null;
  kind: AgendaItemKind;
  majority: MajorityRule;
  /** @format int32 */
  seats: number;
  state: AgendaItemState;
  advanceVoting: boolean;
  options: OptionModel[];
  /**
   * Ballots cast so far, over every channel. Only the count; never what was voted.
   * @format int32
   */
  ballots: number;
  /** The item can no longer be edited: it has votes or has been opened. */
  locked: boolean;
}

export interface AgendaItemRequest {
  /**
   * @minLength 0
   * @maxLength 300
   */
  title: string;
  /**
   * @minLength 0
   * @maxLength 4000
   */
  description?: string | null;
  kind?: AgendaItemKind;
  majority?: MajorityRule;
  /**
   * Election only: the number of seats.
   * @format int32
   * @min 0
   * @max 50
   */
  seats?: number;
  advanceVoting?: boolean;
  /** Election only: the candidates, in ballot order. */
  candidates?: CandidateRequest[];
}

export interface BallotCodeRequest {
  /**
   * @minLength 0
   * @maxLength 32
   */
  code: string;
}

export interface BallotItemModel {
  /** @format uuid */
  id: string;
  /** @format int32 */
  position: number;
  title: string;
  description: string | null;
  kind: AgendaItemKind;
  /** @format int32 */
  seats: number;
  /** An item from the voter's point of view. */
  status: BallotItemStatus;
  options: OptionModel[];
}

export interface BallotSessionModel {
  meetingName: string;
  /** @format date-time */
  startsAt: string;
  location: string | null;
  /** @format date-time */
  advanceOpensAt: string | null;
  /** Where the voting period is for a meeting. */
  phase: VotingPhase;
  items: BallotItemModel[];
}

export interface CandidateRequest {
  /**
   * @minLength 0
   * @maxLength 200
   */
  label: string;
  /**
   * @minLength 0
   * @maxLength 300
   */
  note?: string | null;
}

export interface ChannelCountModel {
  /** @format int32 */
  advance: number;
  /** @format int32 */
  hall: number;
  /** @format int32 */
  paper: number;
  /** @format int32 */
  total: number;
}

/** Signs a member in at the door; a member without a code gets one now, by mail or on paper. */
export interface CheckInRequest {
  /** How a reset code reaches the member. */
  method?: CodeResetMethod;
  /**
   * With Voxa.Abstractions.Models.CodeResetMethod.Mail: a corrected address. Empty: the address on the list.
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  email?: string | null;
}

export interface CheckInResultModel {
  voter: VoterModel;
  /** True when the member got a code now; false when they already had one (sent before the meeting). */
  codeIssued: boolean;
  /** With Voxa.Abstractions.Models.CodeResetMethod.Paper: the new code, shown once and stored only as a hash. */
  paperCode: string | null;
  /**
   * The members this one votes for by proxy who got their code now, in the same mail or on paper with this
   * member's.
   */
  proxies: ProxyCodeModel[];
}

/** An error the PWA caught in the browser. Every field is capped so a report cannot flood the logs or the error webhook. */
export interface ClientErrorReportRequest {
  /**
   * @minLength 0
   * @maxLength 1000
   */
  message: string;
  /**
   * The JavaScript stack trace, when the browser provided one.
   * @minLength 0
   * @maxLength 8000
   */
  stack?: string | null;
  /**
   * Where the PWA caught it: `vue` (component error), `window` (uncaught error) or `promise` (unhandled rejection).
   * @minLength 0
   * @maxLength 20
   */
  source?: string | null;
  /**
   * The Vue component and lifecycle hook that raised it, for `vue` errors.
   * @minLength 0
   * @maxLength 200
   */
  component?: string | null;
  /**
   * The route pattern that was open (such as `/item/:id`), never the address itself.
   * @minLength 0
   * @maxLength 500
   */
  route?: string | null;
  /**
   * @minLength 0
   * @maxLength 100
   */
  appVersion?: string | null;
}

/** The club's name, brand and contact address: public, the app themes itself with it. */
export interface ClubBrandModel {
  clubName: string;
  contactEmail: string | null;
  /** The club's language (Voxa.Abstractions.Languages.Supported), for mails and for devices whose language Voxa lacks. */
  language: string;
  primaryColor: string;
  secondaryColor: string;
  headingFont: string;
  bodyFont: string;
  /**
   * The logo's address relative to the API's base address (api/club/logo with its version), or null without a logo.
   * The address changes with every new logo, so browsers may keep the image.
   */
  logoUrl: string | null;
}

/** Every club setting, for the board's settings page and to copy a club's setup to a new installation. */
export interface ClubSettingsModel {
  clubName: string;
  contactEmail: string | null;
  /** The club's language (Voxa.Abstractions.Languages.Supported), for mails and for devices whose language Voxa lacks. */
  language: string;
  primaryColor: string;
  secondaryColor: string;
  headingFont: string;
  bodyFont: string;
  /** The logo's address, as in Voxa.Abstractions.Models.ClubBrandModel.LogoUrl, or null without a logo. */
  logoUrl: string | null;
  mailFromName: string;
  mailFromAddress: string | null;
  mailReplyTo: string | null;
  /** @format int32 */
  advanceVotingMaxDays: number;
  advanceVotingArticle: string | null;
  minorVoting: MinorVoting;
  /** @format int32 */
  adultAge: number;
  /**
   * How many other members one member may vote for by proxy; 0 when proxy voting is off.
   * @format int32
   */
  proxyMaxPerHolder: number;
  /** The fonts the app bundles; the font settings must be one of these. */
  availableFonts: string[];
}

export interface ClubSettingsRequest {
  /**
   * @minLength 0
   * @maxLength 200
   */
  clubName: string;
  /**
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  contactEmail?: string | null;
  /**
   * One of Voxa.Abstractions.Languages.Supported; empty keeps the default language.
   * @minLength 0
   * @maxLength 8
   */
  language?: string | null;
  /**
   * @minLength 1
   * @pattern ^#[0-9A-Fa-f]{6}$
   */
  primaryColor: string;
  /**
   * @minLength 1
   * @pattern ^#[0-9A-Fa-f]{6}$
   */
  secondaryColor: string;
  /**
   * @minLength 0
   * @maxLength 60
   */
  headingFont: string;
  /**
   * @minLength 0
   * @maxLength 60
   */
  bodyFont: string;
  /**
   * @minLength 0
   * @maxLength 200
   */
  mailFromName: string;
  /**
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  mailFromAddress?: string | null;
  /**
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  mailReplyTo?: string | null;
  /**
   * @format int32
   * @min 0
   * @max 365
   */
  advanceVotingMaxDays?: number;
  /**
   * @minLength 0
   * @maxLength 100
   */
  advanceVotingArticle?: string | null;
  minorVoting?: MinorVoting;
  /**
   * @format int32
   * @min 12
   * @max 21
   */
  adultAge?: number;
  /**
   * How many other members one member may vote for by proxy (statutes); 0 turns proxy voting off.
   * @format int32
   * @min 0
   * @max 10
   */
  proxyMaxPerHolder?: number;
}

/** Everything worth keeping after the season: per meeting, the totals of every item. */
export interface ExportModel {
  /** @format date-time */
  exportedAt: string;
  meetings: MeetingExportModel[];
}

export interface ItemOrderRequest {
  itemIds: string[];
}

export interface LiveItemModel {
  /** @format uuid */
  id: string;
  /** @format int32 */
  position: number;
  title: string;
  kind: AgendaItemKind;
  state: AgendaItemState;
  advanceVoting: boolean;
  ballots: ChannelCountModel;
}

/** The live meeting as the board sees it: turnout only, results only for closed items. */
export interface LiveModel {
  /** A meeting in the board's list. */
  meeting: MeetingSummaryModel;
  advanceOpenNow: boolean;
  /** @format uuid */
  screenItemId: string | null;
  items: LiveItemModel[];
}

export interface MeetingExportModel {
  /** A meeting in the board's list. */
  meeting: MeetingSummaryModel;
  results: ResultModel[];
}

/** A meeting with its agenda, for the board. */
export interface MeetingModel {
  /** @format uuid */
  id: string;
  name: string;
  kind: MeetingKind;
  /** @format date-time */
  startsAt: string;
  location: string | null;
  /** The language of the meeting's mails; empty means the club's language. */
  language: string | null;
  status: MeetingStatus;
  advanceVoting: boolean;
  /** @format date-time */
  advanceOpensAt: string | null;
  /** @format int32 */
  itemCount: number;
  /** @format int32 */
  voterCount: number;
  /** @format int32 */
  codesIssued: number;
  /**
   * How many times the board replaced a member's code; each old code stopped working.
   * @format int32
   */
  codesReset: number;
  /**
   * Codes that voted at least once; known after archiving, or live while the codes exist.
   * @format int32
   */
  codesUsed: number;
  /** @format date-time */
  archivedAt: string | null;
  /**
   * The earliest moment advance voting may open: 30 days before the meeting (statutes art. 20.8).
   * @format date-time
   */
  earliestAdvanceOpensAt: string;
  /** @format uuid */
  screenItemId: string | null;
  items: AgendaItemModel[];
}

export interface MeetingRequest {
  /**
   * @minLength 0
   * @maxLength 200
   */
  name: string;
  kind?: MeetingKind;
  /** @format date-time */
  startsAt: string;
  /**
   * @minLength 0
   * @maxLength 300
   */
  location?: string | null;
  /**
   * One of Voxa.Abstractions.Languages.Supported for the meeting's mails, or empty for the club's language.
   * @minLength 0
   * @maxLength 8
   */
  language?: string | null;
  advanceVoting?: boolean;
  /**
   * When advance voting opens; empty means the earliest moment the statutes allow.
   * @format date-time
   */
  advanceOpensAt?: string | null;
}

/** A meeting in the board's list. */
export interface MeetingSummaryModel {
  /** @format uuid */
  id: string;
  name: string;
  kind: MeetingKind;
  /** @format date-time */
  startsAt: string;
  location: string | null;
  /** The language of the meeting's mails; empty means the club's language. */
  language: string | null;
  status: MeetingStatus;
  advanceVoting: boolean;
  /** @format date-time */
  advanceOpensAt: string | null;
  /** @format int32 */
  itemCount: number;
  /** @format int32 */
  voterCount: number;
  /** @format int32 */
  codesIssued: number;
  /**
   * How many times the board replaced a member's code; each old code stopped working.
   * @format int32
   */
  codesReset: number;
  /**
   * Codes that voted at least once; known after archiving, or live while the codes exist.
   * @format int32
   */
  codesUsed: number;
  /** @format date-time */
  archivedAt: string | null;
}

export interface OptionModel {
  /** @format uuid */
  id: string;
  label: string;
  note: string | null;
  role: OptionRole;
}

export interface OptionResultModel {
  /** @format uuid */
  optionId: string;
  label: string;
  role: OptionRole;
  votes: ChannelCountModel;
  elected: boolean;
}

export interface OutboxMailModel {
  to: string;
  subject: string;
  text: string;
  /** @format date-time */
  sentAt: string;
}

export interface PaperCodeModel {
  /** The member the slip is for. */
  name: string;
  code: string;
}

/** Fresh codes for paper slips, one per member. They are shown once and stored only as hashes. */
export interface PaperCodesModel {
  codes: PaperCodeModel[];
}

export interface PaperCodesRequest {
  /**
   * @format int32
   * @min 1
   * @max 500
   */
  count?: number;
}

export interface PaperOptionCount {
  /** @format uuid */
  optionId?: string;
  /**
   * @format int32
   * @min 0
   * @max 100000
   */
  count?: number;
}

export interface PaperVotesRequest {
  /**
   * The number of paper ballots for this item.
   * @format int32
   * @min 0
   * @max 100000
   */
  ballots?: number;
  options: PaperOptionCount[];
}

export interface ProblemDetails {
  type?: string | null;
  title?: string | null;
  /** @format int32 */
  status?: number | null;
  detail?: string | null;
  instance?: string | null;
  [key: string]: any;
}

/** A code issued for a member who votes by proxy; it went to the member who holds the proxy. */
export interface ProxyCodeModel {
  voter: VoterModel;
  /** On paper: the code, shown once and stored only as a hash. By mail: null. */
  paperCode: string | null;
}

/**
 * Records or takes back a proxy (volmacht): another member of the meeting votes for this one. When this member
 * already has a code, it is replaced and the new one goes to whoever votes now (the holder, or the member again when
 * the proxy is taken back), by mail or on paper; the old code stops working and the items it voted on stay voted.
 */
export interface ProxyRequest {
  /**
   * The member who will vote for this one. Empty: the member votes again themselves.
   * @format uuid
   */
  holderId?: string | null;
  /** How a reset code reaches the member. */
  method?: CodeResetMethod;
  /**
   * With Voxa.Abstractions.Models.CodeResetMethod.Mail: another address. Empty: the address on the list.
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  email?: string | null;
}

export interface ProxyResultModel {
  voter: VoterModel;
  /** With Voxa.Abstractions.Models.CodeResetMethod.Paper and a code that moved: the new code, shown once. */
  paperCode: string | null;
}

/** Replaces a member's code with a new one; the old code stops working. */
export interface ResetCodeRequest {
  /** How a reset code reaches the member. */
  method?: CodeResetMethod;
  /**
   * With Voxa.Abstractions.Models.CodeResetMethod.Mail: a corrected address. Empty: the address on the list.
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  email?: string | null;
}

export interface ResetCodeResultModel {
  /** The members whose code was reset: the member, and with a mail that did not arrive, everyone in it. */
  voters: VoterModel[];
  /** With Voxa.Abstractions.Models.CodeResetMethod.Paper: the new code, shown once and stored only as a hash. */
  paperCode: string | null;
}

/** The totals of a closed item. */
export interface ResultModel {
  /** @format uuid */
  itemId: string;
  /** @format uuid */
  meetingId: string;
  /** @format int32 */
  position: number;
  title: string;
  kind: AgendaItemKind;
  majority: MajorityRule;
  /** @format int32 */
  seats: number;
  ballots: ChannelCountModel;
  options: OptionResultModel[];
  /**
   * The votes that count: for plus against, or the ballots that are not blank.
   * @format int32
   */
  validVotes: number;
  /**
   * The number of votes needed: more than half, or two thirds, of Voxa.Abstractions.Models.ResultModel.ValidVotes.
   * @format int32
   */
  votesNeeded: number;
  /** How an item ended. Elections and proposals use different values. */
  outcome: ResultOutcome;
  /**
   * How many times the board replaced a member's code in this meeting. Shown with the result, so a reset (which
   * could be used to take over a member's vote) never goes unnoticed.
   * @format int32
   */
  codesReset: number;
}

/**
 * The hall screen of one agenda item, for a slide in the meeting's presentation: the item before it opens, its count
 * while it is open, and its result once the board has put that on the hall screen.
 */
export interface ScreenItemModel {
  meetingName: string;
  /** @format int32 */
  position: number;
  title: string;
  state: AgendaItemState;
  openItem: LiveItemModel;
  /** The totals of a closed item. */
  result: ResultModel;
}

/** What the hall screen shows: the open item and its count, or a result the board put on screen. */
export interface ScreenModel {
  meetingName: string;
  openItem: LiveItemModel;
  /** The totals of a closed item. */
  result: ResultModel;
}

export interface ScreenRequest {
  /**
   * A closed item to show on the hall screen, or empty to show the open item again.
   * @format uuid
   */
  itemId?: string | null;
}

export interface SendCodesResultModel {
  /** @format int32 */
  sent: number;
  /** @format int32 */
  failed: number;
  /**
   * Voters without an e-mail address; they need a paper code.
   * @format int32
   */
  withoutEmail: number;
}

export interface SignInRequest {
  /**
   * @minLength 0
   * @maxLength 200
   */
  password: string;
}

export interface TestMailRequest {
  /**
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  email: string;
}

export interface VoteRequest {
  /**
   * @minLength 0
   * @maxLength 32
   */
  code: string;
  /** @format uuid */
  itemId?: string;
  /** The chosen option, or for an election the chosen candidates or only the blank option. */
  optionIds: string[];
}

export interface VoterImportRequest {
  /**
   * The member list as CSV text (comma or semicolon), with a header row. See docs/voxa.md.
   * @minLength 0
   * @maxLength 2000000
   */
  csv: string;
}

/** What an import did with the voter list, which it replaced. */
export interface VoterImportResultModel {
  /**
   * Voters put on the list.
   * @format int32
   */
  imported: number;
  /** @format int32 */
  viaGuardian: number;
  /** @format int32 */
  withoutEmail: number;
  /** Rows that were left out, such as suspended members, with the reason. */
  skipped: string[];
}

export interface VoterListModel {
  /** @format int32 */
  total: number;
  /** @format int32 */
  viaGuardian: number;
  /** @format int32 */
  withoutEmail: number;
  /** @format int32 */
  codesSent: number;
  /**
   * Members signed in at the door as present.
   * @format int32
   */
  checkedIn: number;
  /**
   * True when delivery is reported: Mailgun with a webhook signing key, or the test mailbox. Otherwise every mailed
   * code stays at Sent.
   */
  deliveryTracking: boolean;
  /**
   * Voters whose code mail could not be delivered and can be sent again.
   * @format int32
   */
  undelivered: number;
  /**
   * How many times a member's code was reset; each reset made the old code invalid.
   * @format int32
   */
  codesReset: number;
  /**
   * Members who vote through another member by proxy.
   * @format int32
   */
  proxies: number;
  /**
   * How many other members one member may vote for by proxy (club setting); 0 when proxy voting is off.
   * @format int32
   */
  proxyMaxPerHolder: number;
  voters: VoterModel[];
}

export interface VoterModel {
  /** @format uuid */
  id: string;
  name: string;
  email: string | null;
  guardianName: string | null;
  codeSent: boolean;
  /** Signed in at the door as present. */
  checkedIn: boolean;
  mailDelivery: MailDelivery;
  /** Why the code mail could not be delivered, when Voxa.Abstractions.Models.VoterModel.MailDelivery is Failed. */
  mailError: string | null;
  /**
   * The agenda items this member's code has voted on (with an earlier code too, after a reset). It says that the
   * member voted, never what.
   */
  votedItemIds: string[];
  /**
   * The member who votes for this one by proxy and holds their code, or null.
   * @format uuid
   */
  proxyHolderId: string | null;
}

export interface VoterRequest {
  /**
   * @minLength 0
   * @maxLength 200
   */
  name: string;
  /**
   * @format email
   * @minLength 0
   * @maxLength 320
   */
  email?: string | null;
  /**
   * @minLength 0
   * @maxLength 200
   */
  guardianName?: string | null;
}

export interface WipeRequest {
  /**
   * Must be the confirm word (WISSEN in Dutch, WIPE in English), so nobody wipes the data by accident.
   * @minLength 1
   */
  confirm: string;
}

export type QueryParamsType = Record<string | number, any>;
export type ResponseFormat = keyof Omit<Body, "body" | "bodyUsed">;

export interface FullRequestParams extends Omit<RequestInit, "body"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseFormat;
  /** request body */
  body?: unknown;
  /** base url */
  baseUrl?: string;
  /** request cancellation token */
  cancelToken?: CancelToken;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown> {
  baseUrl?: string;
  baseApiParams?: Omit<RequestParams, "baseUrl" | "cancelToken" | "signal">;
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<RequestParams | void> | RequestParams | void;
  customFetch?: typeof fetch;
}

export interface HttpResponse<D extends unknown, E extends unknown = unknown>
  extends Response {
  data: D;
  error: E;
}

type CancelToken = Symbol | string | number;

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "";
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private abortControllers = new Map<CancelToken, AbortController>();
  private customFetch = (...fetchParams: Parameters<typeof fetch>) =>
    fetch(...fetchParams);

  private baseApiParams: RequestParams = {
    credentials: "same-origin",
    headers: {},
    redirect: "follow",
    referrerPolicy: "no-referrer",
  };

  constructor(apiConfig: ApiConfig<SecurityDataType> = {}) {
    Object.assign(this, apiConfig);
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected encodeQueryParam(key: string, value: any) {
    const encodedKey = encodeURIComponent(key);
    return `${encodedKey}=${encodeURIComponent(typeof value === "number" ? value : `${value}`)}`;
  }

  protected addQueryParam(query: QueryParamsType, key: string) {
    return this.encodeQueryParam(key, query[key]);
  }

  protected addArrayQueryParam(query: QueryParamsType, key: string) {
    const value = query[key];
    return value.map((v: any) => this.encodeQueryParam(key, v)).join("&");
  }

  protected toQueryString(rawQuery?: QueryParamsType): string {
    const query = rawQuery || {};
    const keys = Object.keys(query).filter(
      (key) => "undefined" !== typeof query[key],
    );
    return keys
      .map((key) =>
        Array.isArray(query[key])
          ? this.addArrayQueryParam(query, key)
          : this.addQueryParam(query, key),
      )
      .join("&");
  }

  protected addQueryParams(rawQuery?: QueryParamsType): string {
    const queryString = this.toQueryString(rawQuery);
    return queryString ? `?${queryString}` : "";
  }

  private contentFormatters: Record<ContentType, (input: any) => any> = {
    [ContentType.Json]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.JsonApi]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.Text]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    [ContentType.FormData]: (input: any) => {
      if (input instanceof FormData) {
        return input;
      }

      return Object.keys(input || {}).reduce((formData, key) => {
        const property = input[key];
        formData.append(
          key,
          property instanceof Blob
            ? property
            : typeof property === "object" && property !== null
              ? JSON.stringify(property)
              : `${property}`,
        );
        return formData;
      }, new FormData());
    },
    [ContentType.UrlEncoded]: (input: any) => this.toQueryString(input),
  };

  protected mergeRequestParams(
    params1: RequestParams,
    params2?: RequestParams,
  ): RequestParams {
    return {
      ...this.baseApiParams,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...(this.baseApiParams.headers || {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected createAbortSignal = (
    cancelToken: CancelToken,
  ): AbortSignal | undefined => {
    if (this.abortControllers.has(cancelToken)) {
      const abortController = this.abortControllers.get(cancelToken);
      if (abortController) {
        return abortController.signal;
      }
      return void 0;
    }

    const abortController = new AbortController();
    this.abortControllers.set(cancelToken, abortController);
    return abortController.signal;
  };

  public abortRequest = (cancelToken: CancelToken) => {
    const abortController = this.abortControllers.get(cancelToken);

    if (abortController) {
      abortController.abort();
      this.abortControllers.delete(cancelToken);
    }
  };

  public request = async <T = any, E = any>({
    body,
    secure,
    path,
    type,
    query,
    format,
    baseUrl,
    cancelToken,
    ...params
  }: FullRequestParams): Promise<HttpResponse<T, E>> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || ContentType.Json];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== ContentType.FormData
            ? { "Content-Type": type }
            : {}),
        },
        signal:
          (cancelToken
            ? this.createAbortSignal(cancelToken)
            : requestParams.signal) || null,
        body:
          typeof body === "undefined" || body === null
            ? null
            : payloadFormatter(body),
      },
    ).then(async (response) => {
      const r = response as HttpResponse<T, E>;
      r.data = null as unknown as T;
      r.error = null as unknown as E;

      const responseToParse = responseFormat ? response.clone() : response;
      const data = !responseFormat
        ? r
        : await responseToParse[responseFormat]()
            .then((data) => {
              if (r.ok) {
                r.data = data;
              } else {
                r.error = data;
              }
              return r;
            })
            .catch((e) => {
              r.error = e;
              return r;
            });

      if (cancelToken) {
        this.abortControllers.delete(cancelToken);
      }

      if (!response.ok) throw data;
      return data;
    });
  };
}

/**
 * @title Voxa
 * @version v1
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  admin = {
    /**
     * No description
     *
     * @tags AdminClub
     * @name AdminClubList
     * @request GET:/api/admin/club
     */
    adminClubList: (params: RequestParams = {}) =>
      this.request<ClubSettingsModel, any>({
        path: `/api/admin/club`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminClub
     * @name AdminClubUpdate
     * @request PUT:/api/admin/club
     */
    adminClubUpdate: (data: ClubSettingsRequest, params: RequestParams = {}) =>
      this.request<ClubSettingsModel, any>({
        path: `/api/admin/club`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminClub
     * @name AdminClubLogoUpdate
     * @summary Replaces the logo: a PNG, JPEG, SVG or WebP file of at most 700 kB, as multipart form field `file`.
     * @request PUT:/api/admin/club/logo
     */
    adminClubLogoUpdate: (
      data: {
        /** @format binary */
        file?: File;
      },
      params: RequestParams = {},
    ) =>
      this.request<ClubSettingsModel, any>({
        path: `/api/admin/club/logo`,
        method: "PUT",
        body: data,
        type: ContentType.FormData,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminClub
     * @name AdminClubLogoDelete
     * @request DELETE:/api/admin/club/logo
     */
    adminClubLogoDelete: (params: RequestParams = {}) =>
      this.request<ClubSettingsModel, any>({
        path: `/api/admin/club/logo`,
        method: "DELETE",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminData
     * @name AdminDataExportList
     * @summary The totals of every meeting, to keep before the data is wiped.
     * @request GET:/api/admin/data/export
     */
    adminDataExportList: (params: RequestParams = {}) =>
      this.request<ExportModel, any>({
        path: `/api/admin/data/export`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminData
     * @name AdminDataWipeCreate
     * @summary Deletes every meeting, code, voter and total. The club settings stay.
     * @request POST:/api/admin/data/wipe
     */
    adminDataWipeCreate: (data: WipeRequest, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/api/admin/data/wipe`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminData
     * @name AdminDataDemoCreate
     * @summary Trial setup only: a demo meeting whose codes go to the test mailbox.
     * @request POST:/api/admin/data/demo
     */
    adminDataDemoCreate: (params: RequestParams = {}) =>
      this.request<MeetingModel, any>({
        path: `/api/admin/data/demo`,
        method: "POST",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminData
     * @name AdminDataOutboxList
     * @summary Trial setup only: the mails in the test mailbox, newest first.
     * @request GET:/api/admin/data/outbox
     */
    adminDataOutboxList: (params: RequestParams = {}) =>
      this.request<OutboxMailModel[], any>({
        path: `/api/admin/data/outbox`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminItems
     * @name AdminItemsUpdate
     * @request PUT:/api/admin/items/{id}
     */
    adminItemsUpdate: (
      id: string,
      data: AgendaItemRequest,
      params: RequestParams = {},
    ) =>
      this.request<AgendaItemModel, any>({
        path: `/api/admin/items/${id}`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminItems
     * @name AdminItemsDelete
     * @request DELETE:/api/admin/items/{id}
     */
    adminItemsDelete: (id: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/api/admin/items/${id}`,
        method: "DELETE",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminItems
     * @name AdminItemsOpenCreate
     * @request POST:/api/admin/items/{id}/open
     */
    adminItemsOpenCreate: (id: string, params: RequestParams = {}) =>
      this.request<AgendaItemModel, any>({
        path: `/api/admin/items/${id}/open`,
        method: "POST",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminItems
     * @name AdminItemsCloseCreate
     * @request POST:/api/admin/items/{id}/close
     */
    adminItemsCloseCreate: (id: string, params: RequestParams = {}) =>
      this.request<AgendaItemModel, any>({
        path: `/api/admin/items/${id}/close`,
        method: "POST",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminItems
     * @name AdminItemsResultList
     * @summary The result of a closed item. 403 while the item is still open or waiting.
     * @request GET:/api/admin/items/{id}/result
     */
    adminItemsResultList: (id: string, params: RequestParams = {}) =>
      this.request<ResultModel, any>({
        path: `/api/admin/items/${id}/result`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminItems
     * @name AdminItemsPaperUpdate
     * @request PUT:/api/admin/items/{id}/paper
     */
    adminItemsPaperUpdate: (
      id: string,
      data: PaperVotesRequest,
      params: RequestParams = {},
    ) =>
      this.request<ResultModel, any>({
        path: `/api/admin/items/${id}/paper`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsList
     * @request GET:/api/admin/meetings
     */
    adminMeetingsList: (params: RequestParams = {}) =>
      this.request<MeetingSummaryModel[], any>({
        path: `/api/admin/meetings`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsCreate
     * @request POST:/api/admin/meetings
     */
    adminMeetingsCreate: (data: MeetingRequest, params: RequestParams = {}) =>
      this.request<MeetingModel, any>({
        path: `/api/admin/meetings`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsDetail
     * @request GET:/api/admin/meetings/{id}
     */
    adminMeetingsDetail: (id: string, params: RequestParams = {}) =>
      this.request<MeetingModel, any>({
        path: `/api/admin/meetings/${id}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsUpdate
     * @request PUT:/api/admin/meetings/{id}
     */
    adminMeetingsUpdate: (
      id: string,
      data: MeetingRequest,
      params: RequestParams = {},
    ) =>
      this.request<MeetingModel, any>({
        path: `/api/admin/meetings/${id}`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsDelete
     * @request DELETE:/api/admin/meetings/{id}
     */
    adminMeetingsDelete: (id: string, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/api/admin/meetings/${id}`,
        method: "DELETE",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsCopyCreate
     * @summary A new draft with the same agenda, a year later.
     * @request POST:/api/admin/meetings/{id}/copy
     */
    adminMeetingsCopyCreate: (id: string, params: RequestParams = {}) =>
      this.request<MeetingModel, any>({
        path: `/api/admin/meetings/${id}/copy`,
        method: "POST",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsArchiveCreate
     * @summary Closes every item and deletes the codes and the voter list; only the totals remain.
     * @request POST:/api/admin/meetings/{id}/archive
     */
    adminMeetingsArchiveCreate: (id: string, params: RequestParams = {}) =>
      this.request<MeetingModel, any>({
        path: `/api/admin/meetings/${id}/archive`,
        method: "POST",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsItemsCreate
     * @request POST:/api/admin/meetings/{id}/items
     */
    adminMeetingsItemsCreate: (
      id: string,
      data: AgendaItemRequest,
      params: RequestParams = {},
    ) =>
      this.request<AgendaItemModel, any>({
        path: `/api/admin/meetings/${id}/items`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsItemsOrderUpdate
     * @request PUT:/api/admin/meetings/{id}/items/order
     */
    adminMeetingsItemsOrderUpdate: (
      id: string,
      data: ItemOrderRequest,
      params: RequestParams = {},
    ) =>
      this.request<AgendaItemModel[], any>({
        path: `/api/admin/meetings/${id}/items/order`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsLiveList
     * @summary Turnout per item; results only for closed items.
     * @request GET:/api/admin/meetings/{id}/live
     */
    adminMeetingsLiveList: (id: string, params: RequestParams = {}) =>
      this.request<LiveModel, any>({
        path: `/api/admin/meetings/${id}/live`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminMeetings
     * @name AdminMeetingsScreenUpdate
     * @request PUT:/api/admin/meetings/{id}/screen
     */
    adminMeetingsScreenUpdate: (
      id: string,
      data: ScreenRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/api/admin/meetings/${id}/screen`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminSession
     * @name AdminSessionList
     * @request GET:/api/admin/session
     */
    adminSessionList: (params: RequestParams = {}) =>
      this.request<AdminSessionModel, any>({
        path: `/api/admin/session`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminSession
     * @name AdminSessionCreate
     * @request POST:/api/admin/session
     */
    adminSessionCreate: (data: SignInRequest, params: RequestParams = {}) =>
      this.request<AdminSessionModel, any>({
        path: `/api/admin/session`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminSession
     * @name AdminSessionDelete
     * @request DELETE:/api/admin/session
     */
    adminSessionDelete: (params: RequestParams = {}) =>
      this.request<AdminSessionModel, any>({
        path: `/api/admin/session`,
        method: "DELETE",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersList
     * @request GET:/api/admin/meetings/{meetingId}/voters
     */
    adminMeetingsVotersList: (meetingId: string, params: RequestParams = {}) =>
      this.request<VoterListModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersCreate
     * @request POST:/api/admin/meetings/{meetingId}/voters
     */
    adminMeetingsVotersCreate: (
      meetingId: string,
      data: VoterRequest,
      params: RequestParams = {},
    ) =>
      this.request<VoterModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersImportCreate
     * @request POST:/api/admin/meetings/{meetingId}/voters/import
     */
    adminMeetingsVotersImportCreate: (
      meetingId: string,
      data: VoterImportRequest,
      params: RequestParams = {},
    ) =>
      this.request<VoterImportResultModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters/import`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersDelete
     * @request DELETE:/api/admin/meetings/{meetingId}/voters/{voterId}
     */
    adminMeetingsVotersDelete: (
      voterId: string,
      meetingId: string,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/api/admin/meetings/${meetingId}/voters/${voterId}`,
        method: "DELETE",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersSendCreate
     * @request POST:/api/admin/meetings/{meetingId}/voters/send
     */
    adminMeetingsVotersSendCreate: (
      meetingId: string,
      params: RequestParams = {},
    ) =>
      this.request<SendCodesResultModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters/send`,
        method: "POST",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersResetCodeCreate
     * @summary Replaces a member's code by mail or on paper; the old code stops working.
     * @request POST:/api/admin/meetings/{meetingId}/voters/{voterId}/reset-code
     */
    adminMeetingsVotersResetCodeCreate: (
      voterId: string,
      meetingId: string,
      data: ResetCodeRequest,
      params: RequestParams = {},
    ) =>
      this.request<ResetCodeResultModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters/${voterId}/reset-code`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersCheckInCreate
     * @summary Signs a member in at the door; a member without a code gets one now, by mail or on paper.
     * @request POST:/api/admin/meetings/{meetingId}/voters/{voterId}/check-in
     */
    adminMeetingsVotersCheckInCreate: (
      voterId: string,
      meetingId: string,
      data: CheckInRequest,
      params: RequestParams = {},
    ) =>
      this.request<CheckInResultModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters/${voterId}/check-in`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersProxyUpdate
     * @summary Records or takes back a proxy: another member votes for this one and holds their code.
     * @request PUT:/api/admin/meetings/{meetingId}/voters/{voterId}/proxy
     */
    adminMeetingsVotersProxyUpdate: (
      voterId: string,
      meetingId: string,
      data: ProxyRequest,
      params: RequestParams = {},
    ) =>
      this.request<ProxyResultModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters/${voterId}/proxy`,
        method: "PUT",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersPaperCreate
     * @summary Codes for paper slips, shown once.
     * @request POST:/api/admin/meetings/{meetingId}/voters/paper
     */
    adminMeetingsVotersPaperCreate: (
      meetingId: string,
      data: PaperCodesRequest,
      params: RequestParams = {},
    ) =>
      this.request<PaperCodesModel, any>({
        path: `/api/admin/meetings/${meetingId}/voters/paper`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AdminVoters
     * @name AdminMeetingsVotersTestCreate
     * @request POST:/api/admin/meetings/{meetingId}/voters/test
     */
    adminMeetingsVotersTestCreate: (
      meetingId: string,
      data: TestMailRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/api/admin/meetings/${meetingId}/voters/test`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),
  };
  ballot = {
    /**
     * No description
     *
     * @tags Ballot
     * @name BallotSessionCreate
     * @summary The meeting and its items as this code sees them: open, voted, waiting or closed.
     * @request POST:/api/ballot/session
     */
    ballotSessionCreate: (
      data: BallotCodeRequest,
      params: RequestParams = {},
    ) =>
      this.request<BallotSessionModel, any>({
        path: `/api/ballot/session`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Ballot
     * @name BallotVotesCreate
     * @request POST:/api/ballot/votes
     */
    ballotVotesCreate: (data: VoteRequest, params: RequestParams = {}) =>
      this.request<void, any>({
        path: `/api/ballot/votes`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),
  };
  clientErrors = {
    /**
     * No description
     *
     * @tags ClientErrors
     * @name ClientErrorsCreate
     * @request POST:/api/client-errors
     */
    clientErrorsCreate: (
      data: ClientErrorReportRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, any>({
        path: `/api/client-errors`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        ...params,
      }),
  };
  club = {
    /**
     * No description
     *
     * @tags Club
     * @name ClubList
     * @request GET:/api/club
     */
    clubList: (params: RequestParams = {}) =>
      this.request<ClubBrandModel, any>({
        path: `/api/club`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Club
     * @name ClubLogoList
     * @summary The club's logo as an image. With the current version in `v` (the brand's logoUrl) browsers keep it for a year; a new logo gets a new address.
     * @request GET:/api/club/logo
     */
    clubLogoList: (
      query?: {
        v?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<File, void | ProblemDetails>({
        path: `/api/club/logo`,
        method: "GET",
        query: query,
        format: "blob",
        ...params,
      }),
  };
  screen = {
    /**
     * No description
     *
     * @tags Screen
     * @name ScreenDetail
     * @request GET:/api/screen/{meetingId}
     */
    screenDetail: (meetingId: string, params: RequestParams = {}) =>
      this.request<ScreenModel, any>({
        path: `/api/screen/${meetingId}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Screen
     * @name ScreenItemsDetail
     * @summary The hall screen of one agenda item, for its slide in the meeting's presentation.
     * @request GET:/api/screen/{meetingId}/items/{itemId}
     */
    screenItemsDetail: (
      meetingId: string,
      itemId: string,
      params: RequestParams = {},
    ) =>
      this.request<ScreenItemModel, any>({
        path: `/api/screen/${meetingId}/items/${itemId}`,
        method: "GET",
        format: "json",
        ...params,
      }),
  };
}
