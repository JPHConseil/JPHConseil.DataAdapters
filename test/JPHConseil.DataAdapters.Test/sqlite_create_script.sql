CREATE TABLE organization_uuid
(
	id CHAR(36) NOT NULL PRIMARY KEY,
	designation VARCHAR(255) NOT NULL
);

CREATE TABLE organization_bigint
(
	id INTEGER PRIMARY KEY AUTOINCREMENT,
	designation VARCHAR(255) NOT NULL
);

CREATE TABLE user_uuid
(
	id CHAR(36) NOT NULL PRIMARY KEY,
	organization_id CHAR(36) NOT NULL REFERENCES organization_uuid(id) ON DELETE CASCADE,
	email VARCHAR(255) NOT NULL
);

CREATE TABLE user_bigint
(
	id INTEGER PRIMARY KEY AUTOINCREMENT,
	organization_id BIGINT NOT NULL REFERENCES organization_bigint(id),
	email VARCHAR(255) NOT NULL
);

CREATE TABLE entropy
(
	object_name VARCHAR(64) NOT NULL PRIMARY KEY,
	object_entropy BIGINT NOT NULL,
	object_changed_on TIMESTAMP NOT NULL
);