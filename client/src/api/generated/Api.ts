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

export type SettlementReason = "Expired" | "Leaving";

export type SettlementKind = "HolidayFund" | "Payout";

export type RuleKey =
  | "FullTimeWeeklyHours"
  | "Weeks1to5HoursPerYear"
  | "Week6HoursPerYear"
  | "MainHolidayNoticeMonths"
  | "OtherHolidayNoticeMonths"
  | "MainHolidayFirstMonth"
  | "MainHolidayLastMonth"
  | "MaxHolidayDebtWeeks";

export type HolidayRequestError =
  | "EndBeforeStart"
  | "NoWorkingDays"
  | "TooShortNotice"
  | "MainHolidayOutsideWindow"
  | "InsufficientBalance"
  | "ExceedsHolidayDebt"
  | "NegativeOnAugust31";

export type HolidayObstacleKind = "IllBeforeStart" | "IllDuring";

export type DayOffType = "PublicHoliday" | "CompanyDayOff";

export type BalanceWarningKind = "MustBeTakenSoon" | "PayoutSoon" | "Debt";

export type UserRole = "Employee" | "Accountant" | "SystemOwner";

export type RequestStatus = "Pending" | "Approved" | "Declined" | "Withdrawn";

export type HolidayAccount = "Weeks1to5" | "Week6";

export type RequestType = "Holiday" | "Cancellation" | "Transfer";

export interface RequestForApprovalDto {
  request?: HolidayRequestDto;
  employeeName?: string;
  /** @format decimal */
  availableHours?: number;
}

export interface HolidayRequestDto {
  /** @format guid */
  id?: string;
  /** @format guid */
  employeeId?: string;
  type?: RequestType;
  account?: HolidayAccount;
  /** @format date */
  from?: string | null;
  /** @format date */
  to?: string | null;
  /** @format decimal */
  hours?: number;
  isMainHoliday?: boolean;
  status?: RequestStatus;
  /** @format date-time */
  createdAt?: string;
  /** @format date-time */
  decidedAt?: string | null;
  comment?: string | null;
  /** @format guid */
  relatedRequestId?: string | null;
  /** @format int32 */
  earningYear?: number | null;
}

export type ValidationProblemDetails = HttpValidationProblemDetails & {
  errors?: Record<string, string[]>;
  [key: string]: any;
};

export type HttpValidationProblemDetails = ProblemDetails & {
  errors?: Record<string, string[]>;
  [key: string]: any;
};

export interface ProblemDetails {
  type?: string | null;
  title?: string | null;
  /** @format int32 */
  status?: number | null;
  detail?: string | null;
  instance?: string | null;
  [key: string]: any;
}

export interface DecideRequestBody {
  comment?: string | null;
}

export interface LoginResponse {
  token?: string;
  /** @format date-time */
  expiresAt?: string;
  user?: CurrentUserDto;
}

export interface CurrentUserDto {
  /** @format guid */
  id?: string;
  email?: string;
  role?: UserRole;
  /** @format guid */
  employeeId?: string | null;
}

export interface LoginRequest {
  email?: string;
  password?: string;
}

export interface EmployeeBalanceDto {
  /** @format guid */
  employeeId?: string;
  /** @format date */
  on?: string;
  /** @format decimal */
  weeklyHours?: number;
  accounts?: AccountBalanceDto[];
}

export interface AccountBalanceDto {
  account?: HolidayAccount;
  /** @format decimal */
  available?: number;
  /** @format decimal */
  notYetUsable?: number;
  /** @format decimal */
  pending?: number;
  earningYears?: EarningYearBalanceDto[];
}

export interface EarningYearBalanceDto {
  /** @format int32 */
  earningYear?: number;
  /** @format date */
  earnedFrom?: string;
  /** @format date */
  earnedTo?: string;
  /** @format date */
  usableFrom?: string;
  /** @format date */
  expiresOn?: string;
  /** @format decimal */
  accrued?: number;
  /** @format decimal */
  ledger?: number;
  /** @format decimal */
  balance?: number;
}

export interface BalancePointDto {
  /** @format date */
  date?: string;
  /** @format decimal */
  weeks1to5?: number;
  /** @format decimal */
  week6?: number;
}

export interface BalanceOverviewDto {
  /** @format date */
  on?: string;
  employees?: BalanceOverviewRowDto[];
  /** @format decimal */
  totalWeeks1to5Hours?: number;
  /** @format decimal */
  totalWeek6Hours?: number;
  /** @format int32 */
  totalPendingRequests?: number;
}

export interface BalanceOverviewRowDto {
  /** @format guid */
  employeeId?: string;
  name?: string;
  email?: string;
  /** @format decimal */
  weeklyHours?: number;
  /** @format decimal */
  weeks1to5Hours?: number;
  /** @format decimal */
  weeks1to5Days?: number | null;
  /** @format decimal */
  week6Hours?: number;
  /** @format decimal */
  week6Days?: number | null;
  /** @format decimal */
  pendingHours?: number;
  /** @format int32 */
  pendingRequests?: number;
  warnings?: BalanceWarningDto[];
}

export interface BalanceWarningDto {
  kind?: BalanceWarningKind;
  account?: HolidayAccount;
  /** @format date */
  on?: string;
  /** @format decimal */
  hours?: number;
}

export interface CalendarAbsenceDto {
  /** @format guid */
  requestId?: string;
  /** @format guid */
  employeeId?: string;
  /** @format date */
  from?: string;
  /** @format date */
  to?: string;
  account?: HolidayAccount;
  status?: RequestStatus;
}

export interface DayOffDto {
  /** @format guid */
  id?: string;
  /** @format date */
  day?: string;
  name?: string;
  type?: DayOffType;
}

export interface CreateDayOffRequest {
  /** @format date */
  day?: string | null;
  name?: string;
  type?: DayOffType | null;
}

export interface ImportDanishHolidaysRequest {
  includeCompanyDays?: boolean;
}

export interface EmployeeDto {
  /** @format guid */
  id?: string;
  firstName?: string;
  lastName?: string;
  email?: string;
  /** @format date */
  employmentStart?: string;
  /** @format date */
  employmentEnd?: string | null;
}

export interface CreateEmployeeRequest {
  firstName?: string;
  lastName?: string;
  email?: string;
  /** @format date */
  employmentStart?: string | null;
  schedule?: ScheduleDayDto[];
}

export interface ScheduleDayDto {
  /** @format int32 */
  weekday?: number;
  start?: string | null;
  end?: string | null;
}

export interface UpdateEmployeeRequest {
  firstName?: string;
  lastName?: string;
  email?: string;
}

export interface DeactivateEmployeeRequest {
  /** @format date */
  employmentEnd?: string | null;
}

export interface WorkSchedulePeriodDto {
  /** @format guid */
  id?: string;
  /** @format date */
  validFrom?: string;
  /** @format date */
  validTo?: string | null;
  /** @format decimal */
  weeklyHours?: number;
  days?: ScheduleDayDto[];
}

export interface AddWorkScheduleRequest {
  /** @format date */
  validFrom?: string | null;
  days?: ScheduleDayDto[];
}

export interface CancellableHolidayDto {
  /** @format guid */
  holidayRequestId?: string;
  account?: HolidayAccount;
  /** @format date */
  from?: string;
  /** @format date */
  to?: string;
  /** @format decimal */
  hours?: number;
  isMainHoliday?: boolean;
}

export interface EmployerCancellationDto {
  /** @format guid */
  cancellationId?: string;
  /** @format guid */
  holidayRequestId?: string;
  /** @format guid */
  employeeId?: string;
  account?: HolidayAccount;
  /** @format date */
  from?: string;
  /** @format date */
  to?: string;
  /** @format decimal */
  returnedHours?: number;
  reason?: string;
  lossNote?: string | null;
  /** @format date-time */
  cancelledAt?: string;
}

export interface EmployerCancellationRequest {
  /** @format guid */
  holidayRequestId?: string | null;
  reason?: string;
  lossNote?: string | null;
  forceMajeure?: boolean;
}

export interface ObstacleHolidayDto {
  /** @format guid */
  holidayRequestId?: string;
  account?: HolidayAccount;
  /** @format date */
  from?: string;
  /** @format date */
  to?: string;
  /** @format decimal */
  hours?: number;
  isMainHoliday?: boolean;
}

export interface HolidayObstacleDto {
  /** @format guid */
  id?: string;
  /** @format guid */
  holidayRequestId?: string;
  /** @format guid */
  employeeId?: string;
  account?: HolidayAccount;
  /** @format date */
  holidayFrom?: string;
  /** @format date */
  holidayTo?: string;
  kind?: HolidayObstacleKind;
  /** @format date */
  sickFrom?: string;
  /** @format date */
  sickTo?: string;
  documentationReceived?: boolean;
  /** @format int32 */
  waitingDays?: number;
  /** @format decimal */
  returnedHours?: number;
  note?: string | null;
  days?: HolidayObstacleDayDto[];
  /** @format date-time */
  registeredAt?: string;
}

export interface HolidayObstacleDayDto {
  /** @format date */
  date?: string;
  /** @format decimal */
  hours?: number;
  replaced?: boolean;
}

export interface HolidayObstacleRequest {
  /** @format guid */
  holidayRequestId?: string | null;
  /** @format date */
  sickFrom?: string | null;
  /** @format date */
  sickTo?: string | null;
  documentationReceived?: boolean;
  week6SpecialCase?: boolean;
  note?: string | null;
}

export interface HolidayRequestPreviewDto {
  /** @format decimal */
  totalHours?: number;
  days?: HolidayCostDayDto[];
  errors?: HolidayRequestError[];
}

export interface HolidayCostDayDto {
  /** @format date */
  date?: string;
  /** @format decimal */
  hours?: number;
}

export interface CreateHolidayRequestRequest {
  account?: HolidayAccount | null;
  /** @format date */
  from?: string | null;
  /** @format date */
  to?: string | null;
  isMainHoliday?: boolean;
}

export interface CreateTransferRequest {
  account?: HolidayAccount | null;
  /** @format decimal */
  hours?: number | null;
}

export interface RuleDto {
  key?: RuleKey;
  /** @format decimal */
  currentValue?: number;
  /** @format decimal */
  defaultValue?: number;
  changes?: RuleChangeDto[];
}

export interface RuleChangeDto {
  /** @format guid */
  id?: string;
  /** @format decimal */
  value?: number;
  /** @format date */
  validFrom?: string;
}

export interface AddRuleValueRequest {
  key?: RuleKey | null;
  /** @format decimal */
  value?: number | null;
  /** @format date */
  validFrom?: string | null;
}

export interface RulePresetsDto {
  currentPresetId?: string | null;
  presets?: RulePresetDto[];
}

export interface RulePresetDto {
  id?: string;
  name?: string;
  values?: RulePresetValueDto[];
}

export interface RulePresetValueDto {
  key?: RuleKey;
  /** @format decimal */
  value?: number;
}

export interface ApplyPresetRequest {
  /** @format date */
  validFrom?: string | null;
}

export interface SettlementDto {
  /** @format guid */
  employeeId?: string;
  /** @format date */
  on?: string;
  /** @format date */
  employmentEnd?: string | null;
  items?: SettlementItemDto[];
}

export interface SettlementItemDto {
  account?: HolidayAccount;
  /** @format int32 */
  earningYear?: number;
  kind?: SettlementKind;
  reason?: SettlementReason;
  /** @format decimal */
  hours?: number;
}

export interface UserDto {
  /** @format guid */
  id?: string;
  email?: string;
  role?: UserRole;
  /** @format guid */
  employeeId?: string | null;
  /** @format date-time */
  createdAt?: string;
}

export interface CreateUserRequest {
  email?: string;
  password?: string;
  role?: UserRole | null;
  /** @format guid */
  employeeId?: string | null;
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

export type ContentType =
  | "application/json"
  | "application/vnd.api+json"
  | "multipart/form-data"
  | "application/x-www-form-urlencoded"
  | "text/plain";

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "http://localhost:5102";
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
    ["application/json"]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    ["application/vnd.api+json"]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    ["text/plain"]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    ["multipart/form-data"]: (input: any) => {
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
    ["application/x-www-form-urlencoded"]: (input: any) =>
      this.toQueryString(input),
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
  }: FullRequestParams): Promise<T> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || "application/json"];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== "multipart/form-data"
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
      return data.data;
    });
  };
}

/**
 * @title Holiday Planner API
 * @version 1.0.0
 * @baseUrl http://localhost:5102
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  api = {
    /**
     * No description
     *
     * @tags Approvals
     * @name ApprovalsPending
     * @request GET:/api/approvals
     * @secure
     */
    approvalsPending: (params: RequestParams = {}) =>
      this.request<RequestForApprovalDto[], any>({
        path: `/api/approvals`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Approvals
     * @name ApprovalsApprove
     * @request POST:/api/approvals/{id}/approve
     * @secure
     */
    approvalsApprove: (
      id: string,
      data: DecideRequestBody,
      params: RequestParams = {},
    ) =>
      this.request<
        HolidayRequestDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/approvals/${id}/approve`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Approvals
     * @name ApprovalsDecline
     * @request POST:/api/approvals/{id}/decline
     * @secure
     */
    approvalsDecline: (
      id: string,
      data: DecideRequestBody,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestDto, ProblemDetails>({
        path: `/api/approvals/${id}/decline`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Auth
     * @name AuthLogin
     * @request POST:/api/Auth/login
     */
    authLogin: (data: LoginRequest, params: RequestParams = {}) =>
      this.request<LoginResponse, ProblemDetails>({
        path: `/api/Auth/login`,
        method: "POST",
        body: data,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Auth
     * @name AuthMe
     * @request GET:/api/Auth/me
     */
    authMe: (params: RequestParams = {}) =>
      this.request<CurrentUserDto, any>({
        path: `/api/Auth/me`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balances
     * @name BalancesMine
     * @request GET:/api/balances/me
     * @secure
     */
    balancesMine: (
      query?: {
        /** @format date */
        on?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<EmployeeBalanceDto, ProblemDetails>({
        path: `/api/balances/me`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balances
     * @name BalancesMyProjection
     * @request GET:/api/balances/me/projection
     * @secure
     */
    balancesMyProjection: (
      query?: {
        /**
         * @format int32
         * @min 1
         * @max 24
         * @default 12
         */
        months?: number;
      },
      params: RequestParams = {},
    ) =>
      this.request<
        BalancePointDto[],
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/balances/me/projection`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balances
     * @name BalancesOverview
     * @request GET:/api/balances/overview
     * @secure
     */
    balancesOverview: (
      query?: {
        /** @format date */
        on?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<BalanceOverviewDto, any>({
        path: `/api/balances/overview`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balances
     * @name BalancesForEmployee
     * @request GET:/api/balances/{employeeId}
     * @secure
     */
    balancesForEmployee: (
      employeeId: string,
      query?: {
        /** @format date */
        on?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<EmployeeBalanceDto, ProblemDetails>({
        path: `/api/balances/${employeeId}`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Balances
     * @name BalancesProjectionForEmployee
     * @request GET:/api/balances/{employeeId}/projection
     * @secure
     */
    balancesProjectionForEmployee: (
      employeeId: string,
      query?: {
        /**
         * @format int32
         * @min 1
         * @max 24
         * @default 12
         */
        months?: number;
      },
      params: RequestParams = {},
    ) =>
      this.request<
        BalancePointDto[],
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/balances/${employeeId}/projection`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Calendar
     * @name CalendarGetAbsences
     * @request GET:/api/calendar/absences
     */
    calendarGetAbsences: (
      query: {
        /** @format date */
        from: string;
        /** @format date */
        to: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<CalendarAbsenceDto[], ValidationProblemDetails>({
        path: `/api/calendar/absences`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags DaysOff
     * @name DaysOffGetAll
     * @request GET:/api/days-off
     */
    daysOffGetAll: (
      query?: {
        /** @format int32 */
        year?: number;
      },
      params: RequestParams = {},
    ) =>
      this.request<DayOffDto[], ValidationProblemDetails>({
        path: `/api/days-off`,
        method: "GET",
        query: query,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags DaysOff
     * @name DaysOffCreate
     * @request POST:/api/days-off
     * @secure
     */
    daysOffCreate: (data: CreateDayOffRequest, params: RequestParams = {}) =>
      this.request<DayOffDto, ValidationProblemDetails | ProblemDetails>({
        path: `/api/days-off`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags DaysOff
     * @name DaysOffImportDanish
     * @request POST:/api/days-off/import-danish/{year}
     * @secure
     */
    daysOffImportDanish: (
      year: number,
      data: ImportDanishHolidaysRequest,
      params: RequestParams = {},
    ) =>
      this.request<DayOffDto[], any>({
        path: `/api/days-off/import-danish/${year}`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags DaysOff
     * @name DaysOffDelete
     * @request DELETE:/api/days-off/{id}
     * @secure
     */
    daysOffDelete: (id: string, params: RequestParams = {}) =>
      this.request<void, ProblemDetails>({
        path: `/api/days-off/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesGetAll
     * @request GET:/api/Employees
     */
    employeesGetAll: (params: RequestParams = {}) =>
      this.request<EmployeeDto[], any>({
        path: `/api/Employees`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesCreate
     * @request POST:/api/Employees
     * @secure
     */
    employeesCreate: (
      data: CreateEmployeeRequest,
      params: RequestParams = {},
    ) =>
      this.request<EmployeeDto, ValidationProblemDetails | ProblemDetails>({
        path: `/api/Employees`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesGet
     * @request GET:/api/Employees/{id}
     */
    employeesGet: (id: string, params: RequestParams = {}) =>
      this.request<EmployeeDto, ProblemDetails>({
        path: `/api/Employees/${id}`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesUpdate
     * @request PUT:/api/Employees/{id}
     * @secure
     */
    employeesUpdate: (
      id: string,
      data: UpdateEmployeeRequest,
      params: RequestParams = {},
    ) =>
      this.request<EmployeeDto, ValidationProblemDetails | ProblemDetails>({
        path: `/api/Employees/${id}`,
        method: "PUT",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesDeactivate
     * @request POST:/api/Employees/{id}/deactivate
     * @secure
     */
    employeesDeactivate: (
      id: string,
      data: DeactivateEmployeeRequest,
      params: RequestParams = {},
    ) =>
      this.request<EmployeeDto, ValidationProblemDetails | ProblemDetails>({
        path: `/api/Employees/${id}/deactivate`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesGetSchedules
     * @request GET:/api/Employees/{id}/schedules
     */
    employeesGetSchedules: (id: string, params: RequestParams = {}) =>
      this.request<WorkSchedulePeriodDto[], ProblemDetails>({
        path: `/api/Employees/${id}/schedules`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Employees
     * @name EmployeesAddSchedule
     * @request POST:/api/Employees/{id}/schedules
     * @secure
     */
    employeesAddSchedule: (
      id: string,
      data: AddWorkScheduleRequest,
      params: RequestParams = {},
    ) =>
      this.request<
        WorkSchedulePeriodDto[],
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/Employees/${id}/schedules`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags EmployerCancellations
     * @name EmployerCancellationsCancellable
     * @request GET:/api/employer-cancellations/cancellable
     * @secure
     */
    employerCancellationsCancellable: (
      query?: {
        /** @format guid */
        employeeId?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<CancellableHolidayDto[], any>({
        path: `/api/employer-cancellations/cancellable`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags EmployerCancellations
     * @name EmployerCancellationsList
     * @request GET:/api/employer-cancellations
     * @secure
     */
    employerCancellationsList: (
      query?: {
        /** @format guid */
        employeeId?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<EmployerCancellationDto[], any>({
        path: `/api/employer-cancellations`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags EmployerCancellations
     * @name EmployerCancellationsCreate
     * @request POST:/api/employer-cancellations
     * @secure
     */
    employerCancellationsCreate: (
      data: EmployerCancellationRequest,
      params: RequestParams = {},
    ) =>
      this.request<
        EmployerCancellationDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/employer-cancellations`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayObstacles
     * @name HolidayObstaclesEligible
     * @request GET:/api/holiday-obstacles/eligible
     * @secure
     */
    holidayObstaclesEligible: (
      query?: {
        /** @format guid */
        employeeId?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<ObstacleHolidayDto[], any>({
        path: `/api/holiday-obstacles/eligible`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayObstacles
     * @name HolidayObstaclesList
     * @request GET:/api/holiday-obstacles
     * @secure
     */
    holidayObstaclesList: (
      query?: {
        /** @format guid */
        employeeId?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<HolidayObstacleDto[], any>({
        path: `/api/holiday-obstacles`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayObstacles
     * @name HolidayObstaclesCreate
     * @request POST:/api/holiday-obstacles
     * @secure
     */
    holidayObstaclesCreate: (
      data: HolidayObstacleRequest,
      params: RequestParams = {},
    ) =>
      this.request<
        HolidayObstacleDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/holiday-obstacles`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsPreview
     * @request POST:/api/holiday-requests/preview
     * @secure
     */
    holidayRequestsPreview: (
      data: CreateHolidayRequestRequest,
      params: RequestParams = {},
    ) =>
      this.request<
        HolidayRequestPreviewDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/holiday-requests/preview`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsCreate
     * @request POST:/api/holiday-requests
     * @secure
     */
    holidayRequestsCreate: (
      data: CreateHolidayRequestRequest,
      params: RequestParams = {},
    ) =>
      this.request<
        HolidayRequestDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/holiday-requests`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsMine
     * @request GET:/api/holiday-requests/mine
     * @secure
     */
    holidayRequestsMine: (params: RequestParams = {}) =>
      this.request<HolidayRequestDto[], ProblemDetails>({
        path: `/api/holiday-requests/mine`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsWithdraw
     * @request POST:/api/holiday-requests/{id}/withdraw
     * @secure
     */
    holidayRequestsWithdraw: (id: string, params: RequestParams = {}) =>
      this.request<HolidayRequestDto, ProblemDetails>({
        path: `/api/holiday-requests/${id}/withdraw`,
        method: "POST",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsCancel
     * @request POST:/api/holiday-requests/{id}/cancel
     * @secure
     */
    holidayRequestsCancel: (id: string, params: RequestParams = {}) =>
      this.request<
        HolidayRequestDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/holiday-requests/${id}/cancel`,
        method: "POST",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequests
     * @name HolidayRequestsTransfer
     * @request POST:/api/holiday-requests/transfers
     * @secure
     */
    holidayRequestsTransfer: (
      data: CreateTransferRequest,
      params: RequestParams = {},
    ) =>
      this.request<
        HolidayRequestDto,
        ValidationProblemDetails | ProblemDetails
      >({
        path: `/api/holiday-requests/transfers`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Rules
     * @name RulesGetAll
     * @request GET:/api/rules
     */
    rulesGetAll: (params: RequestParams = {}) =>
      this.request<RuleDto[], any>({
        path: `/api/rules`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Rules
     * @name RulesAdd
     * @request POST:/api/rules
     * @secure
     */
    rulesAdd: (data: AddRuleValueRequest, params: RequestParams = {}) =>
      this.request<RuleChangeDto, ValidationProblemDetails | ProblemDetails>({
        path: `/api/rules`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Rules
     * @name RulesRemove
     * @request DELETE:/api/rules/{id}
     * @secure
     */
    rulesRemove: (id: string, params: RequestParams = {}) =>
      this.request<void, ProblemDetails>({
        path: `/api/rules/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags Rules
     * @name RulesPresets
     * @request GET:/api/rules/presets
     */
    rulesPresets: (params: RequestParams = {}) =>
      this.request<RulePresetsDto, any>({
        path: `/api/rules/presets`,
        method: "GET",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Rules
     * @name RulesApplyPreset
     * @request POST:/api/rules/presets/{id}/apply
     * @secure
     */
    rulesApplyPreset: (
      id: string,
      data: ApplyPresetRequest,
      params: RequestParams = {},
    ) =>
      this.request<RuleDto[], ValidationProblemDetails | ProblemDetails>({
        path: `/api/rules/presets/${id}/apply`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settlements
     * @name SettlementsPreview
     * @request GET:/api/settlements/{employeeId}
     * @secure
     */
    settlementsPreview: (
      employeeId: string,
      query?: {
        /** @format date */
        on?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<SettlementDto, ProblemDetails>({
        path: `/api/settlements/${employeeId}`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Settlements
     * @name SettlementsRecord
     * @request POST:/api/settlements/{employeeId}
     * @secure
     */
    settlementsRecord: (employeeId: string, params: RequestParams = {}) =>
      this.request<SettlementItemDto[], ProblemDetails>({
        path: `/api/settlements/${employeeId}`,
        method: "POST",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersGetAll
     * @request GET:/api/Users
     * @secure
     */
    usersGetAll: (params: RequestParams = {}) =>
      this.request<UserDto[], any>({
        path: `/api/Users`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags Users
     * @name UsersCreate
     * @request POST:/api/Users
     * @secure
     */
    usersCreate: (data: CreateUserRequest, params: RequestParams = {}) =>
      this.request<UserDto, ValidationProblemDetails | ProblemDetails>({
        path: `/api/Users`,
        method: "POST",
        body: data,
        secure: true,
        type: "application/json",
        format: "json",
        ...params,
      }),
  };
}
