use std::collections::HashMap;
use std::error::Error;

use serde::Serialize;
use sqlx::{AnyPool, FromRow};

use crate::product_tags::Acl;

/// A published manufacturer with its localized fields, slug, and picture identifier.
#[derive(Debug, Clone, PartialEq, Eq, Serialize)]
#[serde(rename_all = "camelCase")]
pub struct ManufacturerItem {
    pub id: i64,
    pub name: String,
    pub description: Option<String>,
    pub meta_keywords: Option<String>,
    pub meta_description: Option<String>,
    pub meta_title: Option<String>,
    pub se_name: String,
    pub picture_id: i64,
}

#[derive(Debug, Clone)]
pub struct ManufacturersRequest {
    /// `0` means no store restriction.
    pub store_id: i32,
    pub acl: Acl,
    pub language_id: i32,
}

impl ManufacturersRequest {
    /// Fails closed: a missing or malformed required parameter, or no role ids without
    /// `ignoreAcl=true`, is an error rather than "no filter".
    pub fn from_query(params: &HashMap<String, String>) -> Result<Self, String> {
        let store_id = non_negative(params, "storeId")?;
        let language_id = non_negative(params, "languageId")?;

        let ignore_acl = match params.get("ignoreAcl").map(String::as_str) {
            None | Some("false") => false,
            Some("true") => true,
            Some(other) => return Err(format!("ignoreAcl must be true or false, got '{other}'")),
        };
        let role_ids = match params.get("roleIds").map(String::as_str) {
            None | Some("") => Vec::new(),
            Some(csv) => csv
                .split(',')
                .map(|id| id.parse::<i32>().map_err(|_| format!("roleIds must be a comma-separated list of integers, got '{csv}'")))
                .collect::<Result<Vec<_>, _>>()?,
        };
        let acl = match (ignore_acl, role_ids.is_empty()) {
            (true, _) => Acl::Ignore,
            (false, true) => return Err("roleIds is required unless ignoreAcl=true".to_string()),
            (false, false) => Acl::Roles(role_ids),
        };

        Ok(Self { store_id, acl, language_id })
    }
}

fn non_negative(params: &HashMap<String, String>, name: &str) -> Result<i32, String> {
    let value = params.get(name).ok_or_else(|| format!("{name} is required"))?;
    value
        .parse::<i32>()
        .ok()
        .filter(|&id| id >= 0)
        .ok_or_else(|| format!("{name} must be a non-negative integer, got '{value}'"))
}

#[derive(FromRow)]
struct ManufacturerRow {
    id: i64,
    name: String,
    description: Option<String>,
    meta_keywords: Option<String>,
    meta_description: Option<String>,
    meta_title: Option<String>,
    picture_id: i64,
    localized_name: Option<String>,
    localized_description: Option<String>,
    localized_meta_keywords: Option<String>,
    localized_meta_description: Option<String>,
    localized_meta_title: Option<String>,
    localized_slug: Option<String>,
    default_slug: Option<String>,
}

/// Mirrors `ManufacturerService.GetAllManufacturersAsync` for the public directory list.
pub async fn read_manufacturers(
    pool: &AnyPool,
    request: &ManufacturersRequest,
) -> Result<Vec<ManufacturerItem>, Box<dyn Error + Send + Sync>> {
    let published_languages: i64 = sqlx::query_scalar(r#"SELECT COUNT(*) FROM "Language" WHERE "Published""#)
        .fetch_one(pool)
        .await?;
    // nopCommerce reads localized properties and slugs only when two or more languages are published.
    let localize = request.language_id > 0 && published_languages >= 2;

    let (sql, binds) = manufacturers_query(request);
    let mut query = sqlx::query_as::<_, ManufacturerRow>(&sql);
    for bind in binds {
        query = query.bind(bind);
    }
    let rows = query.fetch_all(pool).await?;

    let items = rows
        .into_iter()
        .map(|row| {
            let localized = |value: Option<String>| value.filter(|value| localize && !value.is_empty());
            ManufacturerItem {
                id: row.id,
                name: localized(row.localized_name).unwrap_or(row.name),
                description: localized(row.localized_description).or(row.description),
                meta_keywords: localized(row.localized_meta_keywords).or(row.meta_keywords),
                meta_description: localized(row.localized_meta_description).or(row.meta_description),
                meta_title: localized(row.localized_meta_title).or(row.meta_title),
                se_name: localized(row.localized_slug).or(row.default_slug).unwrap_or_default(),
                picture_id: row.picture_id,
            }
        })
        .collect();

    Ok(items)
}

/// One query text for PostgreSQL and SQLite, with its bind values in placeholder order.
fn manufacturers_query(request: &ManufacturersRequest) -> (String, Vec<i32>) {
    let mut sql = String::from(
        r#"SELECT CAST(m."Id" AS BIGINT) AS id,
       CAST(m."Name" AS TEXT) AS name,
       CAST(m."Description" AS TEXT) AS description,
       CAST(m."MetaKeywords" AS TEXT) AS meta_keywords,
       CAST(m."MetaDescription" AS TEXT) AS meta_description,
       CAST(m."MetaTitle" AS TEXT) AS meta_title,
       CAST(m."PictureId" AS BIGINT) AS picture_id,
       (SELECT CAST(lp."LocaleValue" AS TEXT) FROM "LocalizedProperty" lp
         WHERE lp."LocaleKeyGroup" = 'Manufacturer' AND lp."LocaleKey" = 'Name'
           AND lp."LanguageId" = $1 AND lp."EntityId" = m."Id"
         ORDER BY lp."Id" LIMIT 1) AS localized_name,
       (SELECT CAST(lp."LocaleValue" AS TEXT) FROM "LocalizedProperty" lp
         WHERE lp."LocaleKeyGroup" = 'Manufacturer' AND lp."LocaleKey" = 'Description'
           AND lp."LanguageId" = $1 AND lp."EntityId" = m."Id"
         ORDER BY lp."Id" LIMIT 1) AS localized_description,
       (SELECT CAST(lp."LocaleValue" AS TEXT) FROM "LocalizedProperty" lp
         WHERE lp."LocaleKeyGroup" = 'Manufacturer' AND lp."LocaleKey" = 'MetaKeywords'
           AND lp."LanguageId" = $1 AND lp."EntityId" = m."Id"
         ORDER BY lp."Id" LIMIT 1) AS localized_meta_keywords,
       (SELECT CAST(lp."LocaleValue" AS TEXT) FROM "LocalizedProperty" lp
         WHERE lp."LocaleKeyGroup" = 'Manufacturer' AND lp."LocaleKey" = 'MetaDescription'
           AND lp."LanguageId" = $1 AND lp."EntityId" = m."Id"
         ORDER BY lp."Id" LIMIT 1) AS localized_meta_description,
       (SELECT CAST(lp."LocaleValue" AS TEXT) FROM "LocalizedProperty" lp
         WHERE lp."LocaleKeyGroup" = 'Manufacturer' AND lp."LocaleKey" = 'MetaTitle'
           AND lp."LanguageId" = $1 AND lp."EntityId" = m."Id"
         ORDER BY lp."Id" LIMIT 1) AS localized_meta_title,
       (SELECT CAST(ur."Slug" AS TEXT) FROM "UrlRecord" ur
         WHERE ur."EntityName" = 'Manufacturer' AND ur."IsActive"
           AND ur."LanguageId" = $1 AND ur."EntityId" = m."Id"
         ORDER BY ur."Id" DESC LIMIT 1) AS localized_slug,
       (SELECT CAST(ur."Slug" AS TEXT) FROM "UrlRecord" ur
         WHERE ur."EntityName" = 'Manufacturer' AND ur."IsActive"
           AND ur."LanguageId" = 0 AND ur."EntityId" = m."Id"
         ORDER BY ur."Id" DESC LIMIT 1) AS default_slug
FROM "Manufacturer" m
WHERE NOT m."Deleted" AND m."Published""#,
    );
    let mut binds = vec![request.language_id];

    if request.store_id > 0 {
        binds.push(request.store_id);
        let store = binds.len();
        sql.push_str(&format!(
            r#"
  AND (NOT EXISTS (SELECT 1 FROM "StoreMapping" WHERE "EntityName" = 'Manufacturer')
       OR NOT m."LimitedToStores"
       OR EXISTS (SELECT 1 FROM "StoreMapping" sm
                   WHERE sm."EntityName" = 'Manufacturer' AND sm."EntityId" = m."Id" AND sm."StoreId" = ${store}))"#
        ));
    }

    if let Acl::Roles(role_ids) = &request.acl {
        let placeholders = role_ids
            .iter()
            .map(|role_id| {
                binds.push(*role_id);
                format!("${}", binds.len())
            })
            .collect::<Vec<_>>()
            .join(", ");
        sql.push_str(&format!(
            r#"
  AND (NOT EXISTS (SELECT 1 FROM "AclRecord" WHERE "EntityName" = 'Manufacturer')
       OR NOT m."SubjectToAcl"
       OR EXISTS (SELECT 1 FROM "AclRecord" acl
                   WHERE acl."EntityName" = 'Manufacturer' AND acl."EntityId" = m."Id" AND acl."CustomerRoleId" IN ({placeholders})))"#
        ));
    }

    sql.push_str(
        r#"
ORDER BY m."DisplayOrder" ASC, m."Id" ASC"#,
    );
    (sql, binds)
}
