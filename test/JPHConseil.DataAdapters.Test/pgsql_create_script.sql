CREATE TABLE organization_uuid
(
	id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
	designation VARCHAR(255) NOT NULL
);

CREATE TABLE organization_bigint
(
	id BIGSERIAL PRIMARY KEY,
	designation VARCHAR(255) NOT NULL
);

CREATE TABLE user_uuid
(
	id UUID DEFAULT gen_random_uuid() PRIMARY KEY,
	organization_id UUID NOT NULL REFERENCES organization_uuid(id) ON DELETE CASCADE,
	email VARCHAR(255) NOT NULL
);

CREATE TABLE user_bigint
(
	id BIGSERIAL PRIMARY KEY,
	organization_id BIGINT NOT NULL REFERENCES organization_bigint(id),
	email VARCHAR(255) NOT NULL
);

CREATE TABLE entropy
(
	object_name VARCHAR(64) NOT NULL PRIMARY KEY,
	object_entropy BIGINT NOT NULL,
	object_changed_on TIMESTAMP NOT NULL
);