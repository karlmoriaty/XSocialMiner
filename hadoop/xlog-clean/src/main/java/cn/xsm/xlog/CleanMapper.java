// Copyright (c) 2026 karlmoriaty. All rights reserved. | XSocialMiner | https://github.com/karlmoriaty
package cn.xsm.xlog;

import java.io.IOException;
import java.text.SimpleDateFormat;

import org.apache.hadoop.io.LongWritable;
import org.apache.hadoop.io.NullWritable;
import org.apache.hadoop.io.Text;
import org.apache.hadoop.mapreduce.Mapper;
import org.apache.hadoop.mapreduce.lib.output.MultipleOutputs;

public class CleanMapper extends Mapper<LongWritable, Text, Text, NullWritable> {

    public enum Counters {
        TOTAL, VALID, INVALID,
        FAIL_EMPTY, FAIL_FIELD, FAIL_DATE, FAIL_STATUS, FAIL_BYTES,
        FAIL_REQUEST, FAIL_PATH, FAIL_UA, FAIL_RT
    }

    private MultipleOutputs<Text, NullWritable> outputs;
    private SimpleDateFormat dayFormat;
    private SimpleDateFormat timeFormat;
    private SimpleDateFormat fullFormat;

    @Override
    protected void setup(Context context) {
        outputs = new MultipleOutputs<>(context);
        dayFormat = new SimpleDateFormat("yyyy-MM-dd");
        timeFormat = new SimpleDateFormat("HH:mm:ss");
        fullFormat = new SimpleDateFormat("yyyy-MM-dd HH:mm:ss");
    }

    @Override
    protected void cleanup(Context context) throws IOException, InterruptedException {
        outputs.close();
    }

    @Override
    protected void map(LongWritable key, Text value, Context context)
            throws IOException, InterruptedException {
        context.getCounter(Counters.TOTAL).increment(1);

        AccessRecord.ParseResult result = AccessRecord.parseLine(value.toString());
        if (result.reason != AccessRecord.Reason.OK) {
            context.getCounter(Counters.INVALID).increment(1);
            context.getCounter(Counters.valueOf("FAIL_" + result.reason.name())).increment(1);
            outputs.write("invalid",
                    new Text(result.reason.name() + "\t" + value.toString()),
                    NullWritable.get());
            return;
        }

        AccessRecord record = result.record;
        String normalized = fullFormat.format(record.time);
        String csv = record.ip + ","
                + record.session + ","
                + dayFormat.format(record.time) + ","
                + timeFormat.format(record.time) + ","
                + record.method + ","
                + AccessRecord.sanitize(record.path) + ","
                + record.status + ","
                + record.bytes + ","
                + record.elapsed + ","
                + record.eventId(normalized);

        context.getCounter(Counters.VALID).increment(1);
        outputs.write("valid", new Text(csv), NullWritable.get());
    }
}
