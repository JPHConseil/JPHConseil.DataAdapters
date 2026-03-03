CREATE TABLE organization_uuid
(
	id BINARY(16) NOT NULL PRIMARY KEY,
	designation VARCHAR(255) NOT NULL
);

CREATE TABLE organization_bigint
(
	id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
	designation VARCHAR(255) NOT NULL
);

CREATE TABLE user_uuid
(
	id BINARY(16) NOT NULL PRIMARY KEY,
	organization_id BINARY(16) NOT NULL REFERENCES organization_uuid(id) ON DELETE CASCADE,
	email VARCHAR(255) NOT NULL
);

CREATE TABLE user_bigint
(
	id BIGINT NOT NULL AUTO_INCREMENT PRIMARY KEY,
	organization_id BIGINT NOT NULL REFERENCES organization_bigint(id),
	email VARCHAR(255) NOT NULL
);

CREATE TABLE entropy
(
	object_name VARCHAR(64) NOT NULL PRIMARY KEY,
	object_entropy BIGINT NOT NULL,
	object_changed_on TIMESTAMP NOT NULL
);