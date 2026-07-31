'use strict';

module.exports = function (grunt) {
  require('time-grunt')(grunt);
  require('load-grunt-tasks')(grunt);

  var servePort = 9000;

  grunt.initConfig({
    pkg: grunt.file.readJSON('package.json'),

    wiredep: {
      app: {
        src: ['index.html'],
        ignorePath: /\.\.\//
      }
    },

    sass: {
      dist: {
        options: {
          implementation: require('sass'),
          sourceMap: true
        },
        files: {
          'dist/styles/app.css': 'styles/app.scss'
        }
      },
      dev: {
        options: {
          implementation: require('sass'),
          sourceMap: true
        },
        files: {
          'styles/app.css': 'styles/app.scss'
        }
      }
    },

    concat: {
      options: {
        separator: ';\n',
        sourceMap: true
      },
      app: {
        src: [
          'app/legacy/globalHelpers.js',
          'app/legacy/jquery.domHelpers.js',
          'app/app.module.js',
          'app/app.constants.js',
          'app/providers/**/*.js',
          'app/factories/**/*.js',
          'app/services/**/*.js',
          'app/filters/**/*.js',
          'app/directives/**/*.js',
          'app/controllers/**/*.js',
          'app/modules/**/*.js',
          'app/app.config.js',
          'app/app.routes.js',
          'app/app.run.js'
        ],
        dest: 'dist/scripts/app.js'
      }
    },

    uglify: {
      options: {
        sourceMap: true,
        mangle: true,
        compress: {
          drop_console: false
        }
      },
      app: {
        files: {
          'dist/scripts/app.min.js': ['dist/scripts/app.js']
        }
      }
    },

    copy: {
      dev: {
        files: [
          { expand: true, cwd: 'i18n', src: '**/*', dest: 'i18n' },
          { expand: true, cwd: 'views', src: '**/*', dest: 'views' },
          { expand: true, cwd: 'bower_components', src: '**/*', dest: 'bower_components' }
        ]
      },
      dist: {
        files: [
          { expand: true, cwd: 'i18n', src: '**/*', dest: 'dist/i18n' },
          { expand: true, cwd: 'views', src: '**/*', dest: 'dist/views' },
          { expand: true, cwd: 'bower_components', src: ['**/*', '!**/*.md'], dest: 'dist/bower_components' },
          { src: 'index.html', dest: 'dist/index.html' }
        ]
      }
    },

    filerev: {
      dist: {
        src: [
          'dist/scripts/*.min.js',
          'dist/styles/*.css'
        ]
      }
    },

    usemin: {
      html: ['dist/index.html'],
      css: ['dist/styles/*.css'],
      js: ['dist/scripts/*.js']
    },

    clean: {
      dist: ['dist'],
      dev: ['styles/app.css', 'styles/app.css.map']
    },

    jshint: {
      options: {
        jshintrc: '.jshintrc',
        reporter: require('jshint').stylish,
        force: true
      },
      app: [
        'app/**/*.js',
        '!app/**/*.spec.js'
      ]
    },

    karma: {
      unit: {
        configFile: 'karma.conf.js',
        singleRun: true
      },
      watch: {
        configFile: 'karma.conf.js',
        singleRun: false,
        autoWatch: true
      }
    },

    connect: {
      options: {
        port: servePort,
        hostname: 'localhost',
        livereload: 35729
      },
      livereload: {
        options: {
          open: true,
          base: ['.']
        }
      },
      dist: {
        options: {
          base: ['dist']
        }
      }
    },

    watch: {
      options: {
        livereload: true
      },
      sass: {
        files: ['styles/**/*.scss'],
        tasks: ['sass:dev']
      },
      js: {
        files: ['app/**/*.js'],
        tasks: ['jshint']
      },
      html: {
        files: ['views/**/*.html', 'index.html']
      }
    }
  });

  grunt.registerTask('serve', [
    'clean:dev',
    'wiredep',
    'sass:dev',
    'connect:livereload',
    'watch'
  ]);

  grunt.registerTask('build', [
    'clean:dist',
    'wiredep',
    'jshint',
    'sass:dist',
    'concat',
    'uglify',
    'copy:dist',
    'filerev',
    'usemin'
  ]);

  grunt.registerTask('test', ['karma:unit']);
  grunt.registerTask('default', ['build']);
};
