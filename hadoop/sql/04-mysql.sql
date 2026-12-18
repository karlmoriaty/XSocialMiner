-- Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
-- MySQL 结果库：xlog_report
CREATE DATABASE IF NOT EXISTS xlog_report DEFAULT CHARACTER SET utf8;

USE xlog_report;

DROP TABLE IF EXISTS dws_pv_uv_daily;
CREATE TABLE dws_pv_uv_daily (
    dt        VARCHAR(10),
    pv        BIGINT,
    uv        BIGINT,
    avg_pages DOUBLE,
    err_rate  DOUBLE
) ENGINE = InnoDB DEFAULT CHARSET = utf8;

DROP TABLE IF EXISTS dws_hour_traffic;
CREATE TABLE dws_hour_traffic (
    dt   VARCHAR(10),
    hour INT,
    pv   BIGINT,
    uv   BIGINT
) ENGINE = InnoDB DEFAULT CHARSET = utf8;

DROP TABLE IF EXISTS dws_url_topn;
CREATE TABLE dws_url_topn (
    dt       VARCHAR(10),
    url_path VARCHAR(512),
    pv       BIGINT,
    rk       INT
) ENGINE = InnoDB DEFAULT CHARSET = utf8;

DROP TABLE IF EXISTS dws_status_dist;
CREATE TABLE dws_status_dist (
    dt     VARCHAR(10),
    status INT,
    cnt    BIGINT,
    ratio  DOUBLE
) ENGINE = InnoDB DEFAULT CHARSET = utf8;

DROP TABLE IF EXISTS dws_node_traffic;
CREATE TABLE dws_node_traffic (
    dt      VARCHAR(10),
    node_ip VARCHAR(32),
    pv      BIGINT,
    uv      BIGINT
) ENGINE = InnoDB DEFAULT CHARSET = utf8;

DROP TABLE IF EXISTS dws_error_rate;
CREATE TABLE dws_error_rate (
    dt       VARCHAR(10),
    total    BIGINT,
    err_cnt  BIGINT,
    err_rate DOUBLE
) ENGINE = InnoDB DEFAULT CHARSET = utf8;
