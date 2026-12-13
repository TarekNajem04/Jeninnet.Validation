//
// Copyright (c) Jeninnet.
// Part of the Jeninnet Platform.
// Repository: https://github.com/TarekNajem04/Jeninnet.Validation
// Licensed under the MIT License.
//
import { supportedRules } from "./client-rule-support.generated.js";
import { defaultMessages } from "./messages.js";

/**
 * Creates a browser-side validator from a client-rules document.
 *
 * @param {object} payload The `ClientRulesDocument` payload.
 * @param {object} [options] Runtime options.
 * @param {string} [options.validatorName] Select a validator by name; defaults to the first.
 * @param {string} [options.culture] Message culture; defaults to `en`.
 * @param {object} [options.messages] Message packs keyed by culture, or a deterministic catalog
 *  with `schemaVersion`, `defaultCulture`, and `cultures`.
 * @returns {{name: string, type: string|null, validate: (model: unknown) => object}}
 */
export function createValidator(payload, options = {}) {
    if(payload === null || typeof payload !== "object" || !Array.isArray(payload.validators) || payload.validators.length === 0) {
        throw new TypeError("A client-rules document with at least one validator is required.");
    }

    const validator = options.validatorName === undefined
        ? payload.validators[0]
        : payload.validators.find(candidate => candidate.name === options.validatorName);

    if(validator === undefined) {
        throw new Error(`Validator '${options.validatorName}' was not found in the client-rules document.`);
    }

    const culture = options.culture ?? "en";
    const messages = options.messages ?? defaultMessages;

    function validate(model) {
        const context = {
            culture,
            messages,
            errors: [],
            needsServer: false
        };

        for(const member of validator.members ?? []) {
            const value = getValue(model, member.name);
            const memberRules = member.rules ?? [];
            const outcomes = [];

            for(let index = 0; index < memberRules.length; index++) {
                outcomes[index] = evaluateRule(
                    memberRules[index],
                    member.name,
                    value,
                    context,
                    model,
                    index,
                    outcomes);
            }
        }

        return {
            validator: validator.name,
            isValid: context.errors.length === 0,
            valid: context.errors.length === 0,
            errors: context.errors,
            needsServer: context.needsServer
        };
    }

    return {
        name: validator.name,
        type: validator.type ?? null,
        validate
    };
}

/**
 * Convenience wrapper around {@link createValidator}.
 */
export function validate(payload, model, options = {}) {
    return createValidator(payload, options).validate(model);
}

/**
 * Returns whether a result contains rules that need the server.
 */
export function needsServer(result) {
    return Boolean(result?.needsServer);
}

function evaluateRule(rule, memberName, value, context, model, index, outcomes) {
    if(isUnsupportedRule(rule, context) || !dependencyAllows(rule, index, outcomes, context)) {
        return skippedRule();
    }

    if(!conditionAllows(rule, model, context)) {
        return skippedRule();
    }

    const passed = passes(rule, value, model);
    if(passed === null) {
        context.needsServer = true;
        return skippedRule();
    }

    if(!passed) {
        addError(rule, memberName, value, context);
    }

    return { passed };
}

function skippedRule() {
    return { passed: true, skipped: true };
}

function isUnsupportedRule(rule, context) {
    if(rule.serverOnly === true || !supportedRules.has(rule.rule)) {
        context.needsServer = true;
        return true;
    }

    return false;
}

function dependencyAllows(rule, index, outcomes, context) {
    if(rule.dependsOn === undefined) {
        return true;
    }

    if(!Number.isInteger(rule.dependsOn) || rule.dependsOn < 0 || rule.dependsOn >= index) {
        context.needsServer = true;
        return false;
    }

    const parent = outcomes[rule.dependsOn];
    if(parent === undefined || parent.skipped) {
        context.needsServer = true;
        return false;
    }

    return parent.passed;
}

function conditionAllows(rule, model, context) {
    if(rule.hasCondition !== true) {
        return true;
    }

    if(rule.condition === undefined) {
        context.needsServer = true;
        return false;
    }

    const applies = evaluateCondition(rule.condition, model);
    if(applies === null) {
        context.needsServer = true;
        return false;
    }

    return applies;
}

function evaluateCondition(condition, model) {
    if(condition === null || typeof condition !== "object") {
        return null;
    }

    if(typeof condition.member !== "string" || condition.member.length === 0) {
        return null;
    }

    const expectedType = condition.valueType;
    if(expectedType !== "string" && expectedType !== "number" &&
       expectedType !== "boolean" && expectedType !== "null") {
        return null;
    }

    const left = getValue(model, condition.member);
    const right = condition.value;

    if(left === undefined) {
        return null;
    }

    if(expectedType === "null" ? right !== null : typeof right !== expectedType) {
        return null;
    }

    const result = compareValues(left, condition.operator, right);
    if(result === null) {
        return null;
    }

    return condition.negated === true ? !result : result;
}

function isComparisonOperator(operator) {
    return operator === "Equal" || operator === "NotEqual" || operator === "GreaterThan" ||
        operator === "GreaterThanOrEqual" || operator === "LessThan" || operator === "LessThanOrEqual";
}

function comparePrimitiveValues(left, right) {
    if(left === null || left === undefined || right === null || right === undefined) {
        return compareNullishValues(left, right);
    }

    if(typeof left === "number" && typeof right === "number") {
        return compareNumbers(left, right);
    }

    if(typeof left === "string" && typeof right === "string") {
        return compareNumbers(left, right);
    }

    if(typeof left === "boolean" && typeof right === "boolean") {
        return left === right ? 0 : 1;
    }

    return null;
}

function compareNullishValues(left, right) {
    if(left === right || (left == null && right == null)) {
        return 0;
    }

    return left == null ? -1 : 1;
}

function compareValues(left, operator, right) {
    if(!isComparisonOperator(operator)) {
        return null;
    }

    const comparison = comparePrimitiveValues(left, right);
    if(comparison === null) {
        return null;
    }

    switch(operator) {
        case "Equal":
            return comparison === 0;
        case "NotEqual":
            return comparison !== 0;
        case "GreaterThan":
            return typeof left === "boolean" ? null : comparison > 0;
        case "GreaterThanOrEqual":
            return typeof left === "boolean" ? null : comparison >= 0;
        case "LessThan":
            return typeof left === "boolean" ? null : comparison < 0;
        case "LessThanOrEqual":
            return typeof left === "boolean" ? null : comparison <= 0;
        default:
            return null;
    }
}

function compareWithMember(rule, value, model) {
    const operator = propertyComparisonOperator(rule.rule);
    if(operator === null) {
        return null;
    }

    const otherMember = rule.params?.Other;
    if(typeof otherMember !== "string" || otherMember.length === 0 ||
       otherMember.includes(".") || otherMember.includes("[")) {
        return null;
    }

    const right = getValue(model, otherMember);
    if(value === undefined || right === undefined) {
        return null;
    }

    const relational = operator !== "Equal" && operator !== "NotEqual";
    if(!isApprovedComparisonValue(value, relational) || !isApprovedComparisonValue(right, relational)) {
        return null;
    }

    return compareValues(value, operator, right);
}

function propertyComparisonOperator(ruleName) {
    switch(ruleName) {
        case "PropertyEqual":
            return "Equal";
        case "PropertyNotEqual":
            return "NotEqual";
        case "PropertyGreaterThan":
            return "GreaterThan";
        case "PropertyGreaterThanOrEqual":
            return "GreaterThanOrEqual";
        case "PropertyLessThan":
            return "LessThan";
        case "PropertyLessThanOrEqual":
            return "LessThanOrEqual";
        default:
            return null;
    }
}

function isApprovedComparisonValue(value, relational) {
    if(relational) {
        return typeof value === "number" ? Number.isFinite(value) : typeof value === "string";
    }

    if(value === null) {
        return true;
    }

    if(typeof value === "number") {
        return Number.isFinite(value);
    }

    return typeof value === "string" || typeof value === "boolean";
}

function passes(rule, value, model) {
    switch(rule.rule) {
        case "NotNull":
            return value !== null && value !== undefined;

        case "NotEmpty":
        case "StringNotEmpty":
            return !isEmpty(value);

        case "Length": {
            if(isNil(value)) {
                return true;
            }

            const length = lengthOf(value);
            return length === null || inRange(length, rule.params?.Min, rule.params?.Max);
        }

        case "ExactLength": {
            if(isNil(value)) {
                return true;
            }

            const length = lengthOf(value);
            return length === null || length === toNumber(rule.params?.Length);
        }

        case "Regex":
            return isNilOrEmptyString(value) || matchesPattern(value, rule.params?.Pattern);

        case "Email":
            return isNilOrEmptyString(value) || isEmail(String(value));

        case "Url":
            return isNilOrEmptyString(value) || isUrl(String(value));

        case "IPAddress":
            return isNilOrEmptyString(value) || isIpAddress(String(value));

        case "Phone":
            return isNilOrEmptyString(value) || /^\+?\d[\d\s().-]{5,}$/.test(String(value));

        case "CreditCard":
            return isNilOrEmptyString(value) || isCreditCard(String(value));

        case "Base64String":
            return isNilOrEmptyString(value) || isBase64(String(value));

        case "FileExtensions":
            return isNil(value) || hasAllowedExtension(String(value), rule.params?.Extensions);

        case "Contains":
            return isNilOrEmptyString(value) || String(value).includes(String(rule.params?.Value ?? ""));

        case "StartsWith":
            return isNilOrEmptyString(value) || String(value).startsWith(String(rule.params?.Value ?? ""));

        case "EndsWith":
            return isNilOrEmptyString(value) || String(value).endsWith(String(rule.params?.Value ?? ""));

        default:
            return passesCountAndComparison(rule, value, model);
    }
}

function passesCountAndComparison(rule, value, model) {
    switch(rule.rule) {
        case "Count":
            return isNil(value) || inRange(countOf(value), rule.params?.Min, rule.params?.Max);

        case "MinCount":
            return isNil(value) || countOf(value) >= toNumber(rule.params?.Min);

        case "MaxCount":
            return isNil(value) || countOf(value) <= toNumber(rule.params?.Max);

        case "UniqueItems":
            return isNil(value) || !hasDuplicateItems(value);

        case "MultipleOf":
            return isNil(value) || isMultipleOf(value, rule.params?.Divisor);

        case "GreaterThan":
            return isNil(value) || toNumber(value) > toNumber(rule.params?.Threshold);

        case "GreaterThanOrEqual":
            return isNil(value) || toNumber(value) >= toNumber(rule.params?.Threshold);

        case "LessThan":
            return isNil(value) || toNumber(value) < toNumber(rule.params?.Threshold);

        case "LessThanOrEqual":
            return isNil(value) || toNumber(value) <= toNumber(rule.params?.Threshold);

        case "InclusiveBetween":
        case "Range":
            return isNil(value) || inRange(toNumber(value), rule.params?.Min, rule.params?.Max);

        case "ExclusiveBetween":
            return isNil(value) ||
                (toNumber(value) > toNumber(rule.params?.Min) && toNumber(value) < toNumber(rule.params?.Max));

        case "In":
            return isNil(value) || splitValues(rule.params?.Values).includes(String(value));

        case "NotIn":
            return isNil(value) || !splitValues(rule.params?.Values).includes(String(value));

        case "ScalePrecision":
            return isNil(value) || hasScalePrecision(value, rule.params);

        case "After":
        case "Before":
            return isNil(value) || compareDate(value, rule);

        case "MinimumAge":
            return isNil(value) || passesAge(value, rule, true);

        case "MaximumAge":
            return isNil(value) || passesAge(value, rule, false);

        case "PropertyEqual":
        case "PropertyNotEqual":
        case "PropertyGreaterThan":
        case "PropertyGreaterThanOrEqual":
        case "PropertyLessThan":
        case "PropertyLessThanOrEqual":
            return compareWithMember(rule, value, model);

        default:
            return true;
    }
}

function addError(rule, memberName, value, context) {
    const messageKey = rule.messageKey ?? rule.rule;
    const params = {
        ...rule.params,
        PropertyName: rule.displayName ?? memberName
    };

    let message = rule.message;
    if(message === undefined && rule.messageIsAuthored !== true) {
        message = resolveMessage(context.messages, context.culture, messageKey, params, value);
    }

    context.errors.push({
        member: memberName,
        rule: rule.rule,
        messageKey,
        message: message ?? messageKey,
        severity: rule.severity ?? "Error",
        params,
        ...(rule.errorCode === undefined ? {} : { errorCode: rule.errorCode })
    });
}

function resolveMessage(messages, culture, messageKey, params, value) {
    const catalog = messages !== null && typeof messages === "object" &&
        messages.cultures !== null && typeof messages.cultures === "object" &&
        !Array.isArray(messages.cultures);
    const packs = catalog ? messages.cultures : (messages ?? {});
    const defaultCulture = catalog && typeof messages.defaultCulture === "string"
        ? messages.defaultCulture
        : "en";
    const requested = typeof culture === "string" && culture.length > 0 ? culture : defaultCulture;
    const selected = selectPack(packs, requested) ?? selectPack(packs, defaultCulture) ?? {};
    const fallback = selectPack(packs, defaultCulture) ?? {};
    const template = selectTemplate(selected, fallback, messageKey);

    return formatMessage(template, buildFormatParams(params, value));
}

function selectTemplate(selected, fallback, messageKey) {
    if(hasOwn(selected, messageKey)) {
        return selected[messageKey];
    }

    return hasOwn(fallback, messageKey) ? fallback[messageKey] : messageKey;
}

function selectPack(packs, culture) {
    if(hasOwn(packs, culture)) {
        return packs[culture];
    }

    const cultureLower = culture.toLowerCase();
    for(const [key, pack] of Object.entries(packs)) {
        if(key.toLowerCase() === cultureLower) {
            return pack;
        }
    }

    const separator = culture.indexOf("-");
    if(separator <= 0) {
        return undefined;
    }

    const language = culture.slice(0, separator);
    const languageLower = language.toLowerCase();
    for(const [key, pack] of Object.entries(packs)) {
        if(key.toLowerCase() === languageLower) {
            return pack;
        }
    }

    return undefined;
}

function hasOwn(candidate, key) {
    return candidate !== null && typeof candidate === "object" &&
        Object.hasOwn(candidate, key);
}

function buildFormatParams(params, value) {
    const result = { ...params };

    if(result.Count === undefined || result.Count === null) {
        if(Array.isArray(value) || typeof value === "string") {
            result.Count = value.length;
        }
    }

    const aliases = {
        "0": ["From", "ComparisonValue", "Min", "Precision", "Value", "Divisor", "EnumType", "Country", "Policy"],
        "1": ["To", "Max", "Scale"]
    };

    for(const [token, sources] of Object.entries(aliases)) {
        if(result[token] !== undefined && result[token] !== null) {
            continue;
        }

        for(const source of sources) {
            if(result[source] !== undefined && result[source] !== null) {
                result[token] = result[source];
                break;
            }
        }
    }

    return result;
}

function formatMessage(template, params) {
    let result = "";
    let index = 0;

    while(index < template.length) {
        const start = template.indexOf("{", index);

        if(start < 0) {
            result += template.slice(index);
            break;
        }

        const end = template.indexOf("}", start + 1);

        if(end < 0) {
            result += template.slice(index);
            break;
        }

        if(end === start + 1) {
            result += template.slice(index, end + 1);
            index = end + 1;
            continue;
        }

        result += template.slice(index, start);
        result += String(params[template.slice(start + 1, end)] ?? "");
        index = end + 1;
    }

    return result;
}

function getValue(model, memberName) {
    return model === null || model === undefined ? undefined : model[memberName];
}

function isNil(value) {
    return value === null || value === undefined;
}

function isNilOrEmptyString(value) {
    return isNil(value) || value === "";
}

function isEmail(value) {
    if(/\s/.test(value)) {
        return false;
    }

    const at = value.indexOf("@");

    if(at <= 0 || value.includes("@", at + 1)) {
        return false;
    }

    const domain = value.slice(at + 1);
    const lastDot = domain.lastIndexOf(".");

    return lastDot > 0 && lastDot < domain.length - 1;
}

function isEmpty(value) {
    if(isNil(value)) {
        return true;
    }

    if(typeof value === "string") {
        return value.trim().length === 0;
    }

    if(Array.isArray(value)) {
        return value.length === 0;
    }

    if(value instanceof Map || value instanceof Set) {
        return value.size === 0;
    }

    return false;
}

function lengthOf(value) {
    return typeof value === "string" || Array.isArray(value) ? value.length : null;
}

function countOf(value) {
    return typeof value === "string" || Array.isArray(value) ? value.length : 0;
}

function inRange(value, min, max) {
    return value >= toNumber(min) && value <= toNumber(max);
}

function toNumber(value) {
    const number = Number(value);
    return Number.isFinite(number) ? number : 0;
}

function matchesPattern(value, pattern) {
    if(isNil(value) || typeof pattern !== "string") {
        return true;
    }

    try {
        return new RegExp(pattern).test(String(value));
    } catch {
        return true;
    }
}

function isUrl(value) {
    try {
        new URL(value);
        return true;
    } catch {
        return false;
    }
}

function isIpAddress(value) {
    return /^(\d{1,3}\.){3}\d{1,3}$/.test(value) ||
        /^([0-9a-f]{1,4}:){2,7}[0-9a-f]{1,4}$/i.test(value) ||
        value === "::1" ||
        value === "::";
}

function isCreditCard(value) {
    const digits = value.replaceAll(/\D/g, "");

    if(digits.length < 12) {
        return false;
    }

    let sum = 0;
    let double = false;

    for(let i = digits.length - 1; i >= 0; i--) {
        let digit = Number(digits[i]);

        if(double) {
            digit *= 2;
            if(digit > 9) {
                digit -= 9;
            }
        }

        sum += digit;
        double = !double;
    }

    return sum % 10 === 0;
}

function isBase64(value) {
    return /^[A-Za-z0-9+/]*={0,2}$/.test(value) && value.length % 4 === 0;
}

function hasAllowedExtension(value, extensions) {
    const dot = value.lastIndexOf(".");
    const extension = dot >= 0 ? value.slice(dot).toLowerCase() : "";
    const allowed = String(extensions ?? "")
        .split(",")
        .map(staticExtension => staticExtension.trim().toLowerCase())
        .filter(Boolean)
        .map(item => item.startsWith(".") ? item : `.${item}`);

    return allowed.includes(extension);
}

function splitValues(values) {
    return String(values ?? "")
        .split(",")
        .map(value => value.trim())
        .filter(Boolean);
}

function hasScalePrecision(value, params) {
    const precision = toNumber(params?.Precision);
    const scale = toNumber(params?.Scale);
    const text = String(value);
    const [integer, fraction = ""] = text.split(".");

    const normalizedFraction = params?.IgnoreTrailingZeros === true
        ? trimTrailingZeros(fraction)
        : fraction;

    return integer.replace(/\D/g, "").length + normalizedFraction.length <= precision &&
        normalizedFraction.length <= scale;
}

function trimTrailingZeros(value) {
    let end = value.length;

    while(end > 0 && value[end - 1] === "0") {
        end--;
    }

    return end === value.length ? value : value.slice(0, end);
}

function compareDate(value, rule) {
    const date = new Date(value);
    const threshold = new Date(rule.params?.Threshold);

    if(Number.isNaN(date.getTime()) || Number.isNaN(threshold.getTime())) {
        return true;
    }

    return rule.rule === "After" ? date > threshold : date < threshold;
}

// Age rules are client-capable only when the server emitted a fixed AsOf date. Invalid values or
// payloads fail closed: the browser never silently accepts an age it cannot compute.
function passesAge(value, rule, minimum) {
    const years = Number(rule.params?.Years);
    const asOf = parseDateOnly(rule.params?.AsOf);
    const birthDate = parseDateOnly(value);

    if(!Number.isInteger(years) || years < 0 || asOf === null || birthDate === null) {
        return false;
    }

    const today = rule.params?.IncludeToday === true ? asOf : shiftDate(asOf, -1);

    if(compareDateParts(birthDate, today) > 0) {
        return false;
    }

    let age = today.year - birthDate.year;

    if(today.month < birthDate.month ||
       (today.month === birthDate.month && today.day < birthDate.day)) {
        age--;
    }

    return minimum ? age >= years : age <= years;
}

function parseDateOnly(value) {
    if(typeof value !== "string" || value.length === 0) {
        return null;
    }

    const date = new Date(value);

    if(Number.isNaN(date.getTime())) {
        return null;
    }

    return {
        year: date.getUTCFullYear(),
        month: date.getUTCMonth() + 1,
        day: date.getUTCDate()
    };
}

function shiftDate(date, days) {
    const shifted = new Date(Date.UTC(date.year, date.month - 1, date.day + days));

    return {
        year: shifted.getUTCFullYear(),
        month: shifted.getUTCMonth() + 1,
        day: shifted.getUTCDate()
    };
}

function compareDateParts(left, right) {
    if(left.year !== right.year) {
        return left.year < right.year ? -1 : 1;
    }

    if(left.month !== right.month) {
        return left.month < right.month ? -1 : 1;
    }

    if(left.day === right.day) {
        return 0;
    }

    return left.day < right.day ? -1 : 1;
}

function compareNumbers(left, right) {    if(left === right) {
        return 0;
    }

    return left < right ? -1 : 1;
}

function hasDuplicateItems(value) {
    if(!Array.isArray(value)) {
        return false;
    }

    const seen = new Set();

    for(const item of value) {
        const key = typeof item === "object" && item !== null ? JSON.stringify(item) : item;

        if(seen.has(key)) {
            return true;
        }

        seen.add(key);
    }

    return false;
}

function isMultipleOf(value, divisor) {
    const number = Number(value);
    const divisorNumber = Number(divisor);

    if(!Number.isFinite(number)) {
        return false;
    }

    if(!Number.isFinite(divisorNumber) || divisorNumber <= 0) {
        return true;
    }

    const scale = Math.max(decimalPlaces(number), decimalPlaces(divisorNumber));
    const factor = 10 ** Math.min(scale, 12);

    return Math.round(number * factor) % Math.round(divisorNumber * factor) === 0;
}

function decimalPlaces(value) {
    const text = String(value).toLowerCase();

    if(text.includes("e")) {
        const [coefficient, exponentText] = text.split("e");
        const exponent = Number(exponentText);
        const fraction = coefficient.split(".")[1]?.length ?? 0;
        return Math.max(0, fraction - exponent);
    }

    return text.split(".")[1]?.length ?? 0;
}
